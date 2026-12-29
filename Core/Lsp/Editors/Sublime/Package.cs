using System.IO.Compression;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Lsp.Highlighting;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors.Sublime;

internal static class Package
{
	public const string Folder = "Migoto";
	private const string Prefix = "sublime-text-pkg/";

	public static PieceState State(SyntaxPins pins, string folder) =>
		HighlightingFiles.State(pins.Version, [.. pins.SublimeEntries.Select(entry => (Path.Combine(folder, entry.Name), entry.Sha256))]);

	public static IReadOnlyList<string> Install(byte[] zip, string folder)
	{
		var files = Extract(zip, folder);

		foreach (var (path, bytes) in files)
			ManifestEntryWriter.Save(path, bytes);

		return [.. files.Select(file => file.Path)];
	}

	private static List<(string Path, byte[] Bytes)> Extract(byte[] zip, string folder)
	{
		using var archive = new ZipArchive(new MemoryStream(zip));
		var files = archive.Entries
			.Where(entry => entry.FullName.StartsWith(Prefix, StringComparison.Ordinal) && !entry.FullName.EndsWith('/'))
			.Select(entry => (SafePath.Join(folder, entry.FullName[Prefix.Length..]), Read(entry)))
			.ToList();

		return files.Count > 0 ? files : throw new MessageException(MessageCode.LspArchiveEntryMissing, Prefix);
	}

	private static byte[] Read(ZipArchiveEntry entry)
	{
		using var content = new MemoryStream();
		using (var stream = entry.Open())
			stream.CopyTo(content);

		return content.ToArray();
	}
}
