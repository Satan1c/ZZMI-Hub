using System.IO.Compression;
using ZZMI_Hub.Core.Lsp.Highlighting;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Core.Lsp.Editors.Kate;

internal sealed class KateSyntax(XxmiHost host, SyntaxPins pins)
{
	public IReadOnlyList<string> Folders()
	{
		List<string> folders = [Path.Combine(DataHome(), "org.kde.syntax-highlighting", "syntax")];
		var flatpak = Path.Combine(host.Home, ".var", "app", "org.kde.kate");
		if (host.Platform.Os == Platform.Linux && Directory.Exists(flatpak))
			folders.Add(Path.Combine(flatpak, "data", "org.kde.syntax-highlighting", "syntax"));

		return [.. folders.DistinctBy(Path.GetFullPath, PathComparer)];
	}

	public PieceState State() => HighlightingFiles.State(
		pins.Version, [.. Folders().SelectMany(folder => pins.KateEntries.Select(entry => (Path.Combine(folder, entry.Name), entry.Sha256)))]);

	public bool Manages(string path)
	{
		var full = Path.GetFullPath(path);

		return Folders().SelectMany(folder => pins.KateEntries.Select(entry => Path.GetFullPath(Path.Combine(folder, entry.Name))))
			.Any(target => PathComparer.Equals(target, full));
	}

	public IReadOnlyList<string> Install(byte[] zip)
	{
		var contents = pins.KateEntries.Select(entry => (entry.Name, Bytes: Extract(zip, entry))).ToList();
		List<string> written = [];

		foreach (var folder in Folders())
			foreach (var (name, bytes) in contents)
			{
				var target = Path.Combine(folder, name);
				ManifestEntryWriter.Save(target, bytes);
				written.Add(target);
			}

		return written;
	}

	private static byte[] Extract(byte[] zip, PinnedEntry entry)
	{
		using var archive = new ZipArchive(new MemoryStream(zip));
		var found = archive.Entries.FirstOrDefault(candidate => IsNamed(candidate.FullName, entry.Name))
			?? throw new MessageException(MessageCode.LspArchiveEntryMissing, entry.Name);

		using var content = new MemoryStream();
		using (var stream = found.Open())
			stream.CopyTo(content);

		var bytes = content.ToArray();

		return ReleaseChecksum.Of(bytes) == entry.Sha256 ? bytes : throw new MessageException(MessageCode.LspChecksumMismatch, entry.Name);
	}

	private static bool IsNamed(string path, string name)
	{
		var parts = path.Split('/', '\\');

		return parts[^1] == name && parts[..^1].All(part => part.Length > 0 && part != "..");
	}

	private StringComparer PathComparer => host.Platform.IsWindows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

	private string DataHome() => host.Platform.Os switch
	{
		Platform.Windows => host.LocalAppData,
		Platform.MacOs => Path.Combine(host.Home, "Library", "Application Support"),
		_ => host.Variable("XDG_DATA_HOME") is { } data && Path.IsPathRooted(data) ? data : Path.Combine(host.Home, ".local", "share"),
	};
}
