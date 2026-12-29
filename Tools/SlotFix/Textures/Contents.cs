using System.Security.Cryptography;
using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Tools.SlotFix.Textures;

internal sealed class Contents(TextureFiles files)
{
	private const int ChunkBytes = 1024 * 1024;

	private readonly Dictionary<string, string> _hashes = new(StringComparer.OrdinalIgnoreCase);

	public string Of(string resource)
	{
		if (files.PathOf(resource) is not { } path)
			return "name:" + resource.ToLowerInvariant();

		if (!_hashes.TryGetValue(path, out var hash))
			_hashes[path] = hash = Hash(resource);

		return hash;
	}

	private string Hash(string resource) =>
		files.Reading(resource, Digest) ?? "name:" + resource.ToLowerInvariant();

	public static string? Digest(Stream stream)
	{
		if (TextureFiles.Header(stream) is not { } header || !Limits.Reaches(header, stream.Length))
			return null;

		stream.Position = 0;
		using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		var buffer = new byte[ChunkBytes];

		for (var left = TextureLayout.TopLevelEnd(header)!.Value; left > 0;)
		{
			var read = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, left));
			if (read == 0)
				return null;

			hash.AppendData(buffer, 0, read);
			left -= read;
		}

		return Convert.ToHexString(hash.GetHashAndReset());
	}
}
