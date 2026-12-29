using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Lsp.Highlighting;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors.NotepadPlus;

internal sealed partial class NotepadPlusSetup(XxmiHost host, HttpClient client, SyntaxPins pins)
	: EditorSetup(host, client, pins, "notepadpp", "Notepad++")
{
	private const string Program = "notepad++.exe";
	private static readonly string[] ProgramFiles = ["ProgramFiles", "ProgramFiles(x86)"];

	protected override IReadOnlyList<string> ProgramPaths => [Program];

	protected override Message? Unsupported() =>
		Host.Platform.IsWindows ? null : Message.Of(MessageCode.LspEditorUnsupportedSystem, Name);

	protected override EditorLocation Locate() => !Host.Platform.IsWindows
		? EditorLocation.None
		: EditorFolders.Custom(Host, Id, ProgramPaths) ?? EditorLocation.OnPath(Installed());

	protected override HighlightingPlan Plan(EditorLocation location)
	{
		var install = Path.GetDirectoryName(location.Cli)!;
		var settings = File.Exists(Path.Combine(install, "doLocalConf.xml")) ? install : Path.Combine(Host.AppData, "Notepad++");
		var folder = Path.Combine(settings, "userDefineLangs");
		var (chosen, other) = Choose(folder, settings);

		return new HighlightingPlan(folder, chosen, chosen.Name, other.Name, other.Sha256);
	}

	private (PinnedFile Chosen, PinnedFile Other) Choose(string folder, string settings)
	{
		PinnedFile[] variants = [Pins.NotepadLight, Pins.NotepadDark];
		var present = variants.Where(variant => File.Exists(Path.Combine(folder, variant.Name))).ToList();
		var dark = present.Count == 1 ? present[0] == Pins.NotepadDark : IsDarkMode(Path.Combine(settings, "config.xml"));

		return dark ? (Pins.NotepadDark, Pins.NotepadLight) : (Pins.NotepadLight, Pins.NotepadDark);
	}

	private static bool IsDarkMode(string config) => ConfigFile.Read(config) is { } text && DarkMode().IsMatch(text);

	private string? Installed()
	{
		var folders = ProgramFiles.Select(Host.Variable).Where(folder => !string.IsNullOrEmpty(folder));
		var found = folders.Select(folder => Path.Combine(folder!, "Notepad++", Program)).FirstOrDefault(File.Exists);

		return found ?? (Host.Registered.PathOf(Program) is { } registered && File.Exists(registered) ? registered : null);
	}

	protected override PieceState ClientState(EditorLocation location, HighlightingPlan plan) =>
		LspClient.State(Folders(location, plan), Host.ServerPath, IsDark(plan));

	protected override ClientSetup SetUpClient(EditorLocation location, HighlightingPlan plan, XxmiInstall install) =>
		LspClient.Set(Folders(location, plan), install.ServerPath, IsDark(plan));

	private static LspClient.Folders Folders(EditorLocation location, HighlightingPlan plan) =>
		new(Path.GetDirectoryName(location.Cli)!, Path.GetDirectoryName(plan.Folder)!);

	private bool IsDark(HighlightingPlan plan) => plan.File == Pins.NotepadDark;

	[GeneratedRegex(@"<GUIConfig\s+name=""DarkMode""\s+enable=""yes""")]
	private static partial Regex DarkMode();
}
