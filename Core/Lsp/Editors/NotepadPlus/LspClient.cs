using System.Text.Json.Nodes;
using ZZMI_Hub.Core.Lsp.Highlighting;
using ZZMI_Hub.Core.Lsp.Json;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors.NotepadPlus;

internal static class LspClient
{
	private const string Section = "lspservers";

	public readonly record struct Folders(string Install, string Settings)
	{
		public string Plugin => Path.Combine(Install, "plugins", "NppLspClient", "NppLspClient.dll");

		public string Config => Path.Combine(Settings, "plugins", "Config", "NppLspClient", "NppLspClientConfig.toml");
	}

	public static string Name(bool dark) => dark ? "migoto (dark)" : "migoto";

	public static PieceState State(Folders folders, string serverPath, bool dark)
	{
		if (!File.Exists(folders.Plugin))
			return PieceState.Missing;

		var text = ConfigFile.Read(folders.Config);
		if (TomlTable.Body(text, Section, Name(dark)) is not { } body)
			return PieceState.Missing;

		var stale = TomlTable.Body(text, Section, Name(!dark)) is not null;

		return stale || !body.Order().SequenceEqual(Body(serverPath).Order()) ? new PieceState(PieceKind.Outdated, null, serverPath) : PieceState.Present(null);
	}

	public static ClientSetup Set(Folders folders, string serverPath, bool dark)
	{
		var changed = ConfigFile.Edit((folders.Config, text => TomlTable.Remove(TomlTable.Set(text, Section, Name(dark), Body(serverPath)), Section, Name(!dark))));

		return new ClientSetup(changed, File.Exists(folders.Plugin) ? [] : [Message.Of(MessageCode.LspNppPlugin)]);
	}

	private static string[] Body(string serverPath) => ["mode = \"io\"", $"executable = {Literal(serverPath)}", "auto_start_server = true"];

	private static string Literal(string path) => path.Contains('\'') ? JsonValue.Create(path)!.ToJsonString() : $"'{path}'";
}
