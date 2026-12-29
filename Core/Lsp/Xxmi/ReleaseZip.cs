using System.IO.Compression;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Xxmi;

internal sealed class ReleaseZip : IDisposable
{
	private const UnixFileMode Executable = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
		| UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

	private readonly ZipArchive _archive;
	private readonly Platform _platform;
	private readonly string _prefix;

	public ReleaseZip(byte[] bytes, Platform platform)
	{
		_archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
		_platform = platform;
		_prefix = Prefix();
	}

	public void Dispose() => _archive.Dispose();

	public void ExtractEditors(string cacheFolder)
	{
		var editors = _prefix + "editors/";
		var folder = Path.Combine(cacheFolder, "editors");
		if (Directory.Exists(folder))
			Directory.Delete(folder, recursive: true);

		foreach (var entry in _archive.Entries.Where(entry => entry.FullName.StartsWith(editors, StringComparison.Ordinal) && entry.Name.Length > 0))
		{
			var path = SafePath.Join(cacheFolder, entry.FullName[_prefix.Length..]);
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			entry.ExtractToFile(path, overwrite: true);
		}
	}

	public void ExtractPrograms(string installFolder)
	{
		Directory.CreateDirectory(installFolder);
		string[] names = _platform.IsWindows
			? [_platform.CliName, _platform.ServerName, "LICENSE"]
			: [_platform.CliName, _platform.ServerName];

		foreach (var name in names)
			Place(Entry(name), Path.Combine(installFolder, name));
	}

	private string Prefix()
	{
		var server = _platform.ServerName;
		var found = _archive.Entries.FirstOrDefault(entry => entry.FullName == server || entry.FullName.EndsWith("/" + server, StringComparison.Ordinal))
			?? throw new MessageException(MessageCode.LspArchiveEntryMissing, server);

		return found.FullName[..^server.Length];
	}

	private ZipArchiveEntry Entry(string name) =>
		_archive.GetEntry(_prefix + name) ?? throw new MessageException(MessageCode.LspArchiveEntryMissing, name);

	private static void Place(ZipArchiveEntry entry, string path)
	{
		var temp = path + ".tmp";
		try
		{
			entry.ExtractToFile(temp, overwrite: true);
			if (!OperatingSystem.IsWindows() && entry.Name != "LICENSE")
				File.SetUnixFileMode(temp, Executable);

			File.Move(temp, path, overwrite: true);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
		{
			try
			{
				File.Delete(temp);
			}
			catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
			{
				// Ignored: the original error matters more than a leftover temporary file.
			}

			throw new MessageException(Message.Of(MessageCode.LspReplaceFailed, path).Because(Message.From(exception)));
		}
	}
}
