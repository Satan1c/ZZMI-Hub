using ZZMI_Hub.Core.Lsp.Editors.NotepadPlus;
using ZZMI_Hub.Core.Lsp.Highlighting;
using ZZMI_Hub.Core.Lsp.Xxmi;

namespace ZZMI_Hub.Core.Lsp.Editors.Sublime;

internal sealed class SublimeSetup(XxmiHost host, HttpClient client, SyntaxPins pins)
	: EditorSetup(host, client, pins, "sublime", "Sublime Text")
{
	private const string Command = "subl";

	protected override IReadOnlyList<string> ProgramPaths => Host.Platform.IsWindows
		? ["sublime_text.exe"]
		: ["sublime_text", Path.Combine("Contents", "MacOS", "sublime_text")];

	protected override EditorLocation Locate() =>
		EditorFolders.Custom(Host, Id, ProgramPaths) ?? EditorLocation.OnPath(Host.FindExecutable(Command) ?? DefaultInstall());

	protected override HighlightingPlan Plan(EditorLocation location)
	{
		var portable = Path.Combine(Path.GetDirectoryName(location.Cli)!, "Data");
		var settings = location.Source == EditorSource.CustomFolder && Directory.Exists(portable) ? portable : UserFolder();
		var obsolete = Path.Combine("..", "Installed Packages", "Migoto.sublime-package");

		return new HighlightingPlan(Path.Combine(settings, "Packages"), Pins.Sublime, Package.Folder, obsolete, Pins.Sublime.Sha256);
	}

	protected override PieceState HighlightingState(HighlightingPlan plan) =>
		Package.State(Pins, Path.Combine(plan.Folder, plan.Target));

	protected override IReadOnlyList<string> Install(HighlightingPlan plan, byte[] bytes) =>
		Package.Install(bytes, Path.Combine(plan.Folder, plan.Target));

	protected override PieceState ClientState(EditorLocation location, HighlightingPlan plan) =>
		LspClient.State(plan.Folder, Host.ServerPath);

	protected override ClientSetup SetUpClient(EditorLocation location, HighlightingPlan plan, XxmiInstall install) =>
		LspClient.Set(plan.Folder, install.ServerPath);

	private string UserFolder() => Host.Platform.Os switch
	{
		Platform.Windows => Path.Combine(Host.AppData, "Sublime Text"),
		Platform.MacOs => Path.Combine(Host.Home, "Library", "Application Support", "Sublime Text"),
		_ => Path.Combine(Host.Home, ".config", "sublime-text"),
	};

	private string? DefaultInstall()
	{
		var path = Host.Platform.Os switch
		{
			Platform.Windows => Path.Combine(Host.Variable("ProgramFiles") ?? @"C:\Program Files", "Sublime Text", "sublime_text.exe"),
			Platform.MacOs => Path.Combine(Host.SystemRoot, "Applications", "Sublime Text.app"),
			_ => Path.Combine(Host.SystemRoot, "opt", "sublime_text", "sublime_text"),
		};

		return File.Exists(path) || Directory.Exists(path) ? path : null;
	}
}
