using System.Text.Json.Nodes;
using ZZMI_Hub.Core.Lsp.Editors.NotepadPlus;
using ZZMI_Hub.Core.Lsp.Highlighting;
using ZZMI_Hub.Core.Lsp.Json;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors.Sublime;

internal static class LspClient
{
	private const string Server = "xxmi-lsp";
	private const string Package = "LSP";
	private const string PackageControl = "Package Control";
	private const string Selector = "source.migoto";

	public static PieceState State(string packages, string serverPath)
	{
		if (JsonTextEdit.Get(ConfigFile.Read(LanguageServers(packages)), Server) is not { } entry)
			return PieceState.Missing;

		if (FirstCommand(entry) != serverPath)
			return new PieceState(PieceKind.Outdated, null, serverPath);

		return HasPackage(packages, Package) ? PieceState.Present(null) : PieceState.Missing;
	}

	public static ClientSetup Set(string packages, string serverPath)
	{
		var changed = ConfigFile.Edit(
			(LanguageServers(packages), text => JsonTextEdit.SetProperty(text, Server, Entry(serverPath))),
			(Path.Combine(packages, "User", PackageControl + ".sublime-settings"), text => JsonTextEdit.AddToArray(text, "installed_packages", Package)));

		return new ClientSetup(changed, HasPackage(packages, PackageControl) ? [] : [Message.Of(MessageCode.LspSublimePackageControl)]);
	}

	private static string LanguageServers(string packages) => Path.Combine(packages, "User", "LanguageServers.sublime-settings");

	private static JsonObject Entry(string serverPath) => new()
	{
		["enabled"] = true,
		["command"] = new JsonArray(JsonValue.Create(serverPath)),
		["selector"] = Selector,
	};

	private static string? FirstCommand(JsonNode entry) =>
		entry is JsonObject members && members["command"] is JsonArray { Count: > 0 } command
			&& command[0] is JsonValue first && first.TryGetValue(out string? program)
			? program
			: null;

	private static bool HasPackage(string packages, string name) =>
		File.Exists(Path.Combine(Path.GetDirectoryName(packages)!, "Installed Packages", name + ".sublime-package"))
		|| Directory.Exists(Path.Combine(packages, name));
}
