using System.Text.Json;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors;

internal sealed record ManifestFile(
	string Editor, string Root, string Target, string? Source, string? Url, string? Sha256, bool MergeJson);

internal sealed class EditorManifest
{
	private readonly Dictionary<string, Dictionary<string, string>> _roots = [];
	private readonly List<ManifestFile> _files = [];

	public static EditorManifest Load(string path) => Parse(File.ReadAllText(path));

	public static EditorManifest Parse(string json)
	{
		using var document = JsonDocument.Parse(json);
		var root = document.RootElement;
		if (!root.TryGetProperty("manifestVersion", out var version) || version.ValueKind != JsonValueKind.Number || version.GetInt32() != 1)
			throw new MessageException(MessageCode.LspManifestVersion);

		var manifest = new EditorManifest();
		foreach (var entry in root.GetProperty("roots").EnumerateObject())
			manifest._roots[entry.Name] = entry.Value.EnumerateObject().ToDictionary(path => path.Name, path => path.Value.GetString()!);

		foreach (var entry in root.GetProperty("files").EnumerateArray())
			manifest._files.Add(ReadFile(entry));

		return manifest;
	}

	public IEnumerable<ManifestFile> FilesOf(string editor) => _files.Where(file => file.Editor == editor);

	public string? Root(string root, string system) =>
		_roots.TryGetValue(root, out var systems) && systems.TryGetValue(system, out var path) ? path : null;

	private static ManifestFile ReadFile(JsonElement entry)
	{
		var source = Text(entry, "source");
		var url = Text(entry, "url");
		var sha256 = Text(entry, "sha256")?.ToLowerInvariant();
		if ((source is null) == (url is null) || (url is not null && sha256 is null))
			throw new MessageException(MessageCode.LspManifestFileInvalid);

		var mode = Text(entry, "mode") ?? "copy";
		return mode is "copy" or "merge-json"
			? new ManifestFile(Required(entry, "editor"), Required(entry, "root"), Required(entry, "target"), source, url, sha256, mode == "merge-json")
			: throw new MessageException(MessageCode.LspManifestMode, mode);
	}

	private static string Required(JsonElement entry, string name) =>
		Text(entry, name) ?? throw new MessageException(MessageCode.LspManifestFieldMissing, name);

	private static string? Text(JsonElement entry, string name) =>
		entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
