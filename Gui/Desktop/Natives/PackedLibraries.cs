using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace ZZMI_Hub.Gui.Desktop.Natives;

internal readonly record struct PackedLibrary(string FileName, Func<Stream> Open);

internal static class PackedLibraries
{
	public const string Prefix = "native/";
	public const string Suffix = ".br";
	private const int BufferSize = 81920;

	public static List<PackedLibrary> In(Assembly assembly) =>
	[
		.. assembly.GetManifestResourceNames()
			.Where(name => name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(Suffix, StringComparison.Ordinal))
			.Order(StringComparer.Ordinal)
			.Select(name => new PackedLibrary(name[Prefix.Length..^Suffix.Length], () => assembly.GetManifestResourceStream(name)!)),
	];

	public static Dictionary<string, string> Unpack(IReadOnlyList<PackedLibrary> libraries, string root)
	{
		if (libraries.Count == 0)
			return [];

		var folder = Directory.CreateDirectory(Path.Combine(root, Fingerprint(libraries))).FullName;
		var unpacked = libraries.ToDictionary(library => library.FileName, library => Unpacked(library, folder));

		Prune(root, Path.GetFileName(folder));
		return unpacked;
	}

	public static string? Find(IReadOnlyDictionary<string, string> unpacked, string name) => unpacked
		.Where(library => library.Key.Equals(name, StringComparison.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(library.Key).Equals(name, StringComparison.OrdinalIgnoreCase))
		.Select(library => library.Value)
		.FirstOrDefault();

	private static string Unpacked(PackedLibrary library, string folder)
	{
		var path = Path.Combine(folder, library.FileName);
		if (File.Exists(path))
			return path;

		var partial = $"{path}.{Guid.NewGuid():N}.part";
		using (var input = new BrotliStream(library.Open(), CompressionMode.Decompress))
		using (var output = File.Create(partial))
			input.CopyTo(output);

		try
		{
			File.Move(partial, path);
		}
		catch (IOException) when (File.Exists(path))
		{
			// Ignored: another copy of the app has already unpacked the library.
			File.Delete(partial);
		}

		return path;
	}

	private static void Prune(string root, string keep)
	{
		foreach (var old in Directory.GetDirectories(root).Where(d => Path.GetFileName(d) != keep))
		{
			try
			{
				Directory.Delete(old, recursive: true);
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
				// Ignored: an earlier version of the app may still use the folder, and the next start tries again.
			}
		}
	}

	private static string Fingerprint(IReadOnlyList<PackedLibrary> libraries)
	{
		using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		foreach (var library in libraries)
		{
			hash.AppendData(Encoding.UTF8.GetBytes(library.FileName));
			using var stream = library.Open();
			var buffer = new byte[BufferSize];
			for (var read = stream.Read(buffer); read > 0; read = stream.Read(buffer))
				hash.AppendData(buffer.AsSpan(0, read));
		}

		return Convert.ToHexString(hash.GetHashAndReset())[..16].ToLowerInvariant();
	}
}
