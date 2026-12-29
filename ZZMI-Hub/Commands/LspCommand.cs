using ZZMI_Hub.Cli;
using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Setup;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Output;

namespace ZZMI_Hub.Commands;

internal sealed class LspCommand : ICommand
{
	public string Name => "lsp";

	public string Summary => "Install the xxmi-lang language server and set up editors for it, e.g. `lsp setup vscode`";

	public string Usage => "status [--latest] [--check] | install | setup [<editor-id>...] | folder <editor-id> <path> | folder <editor-id> --clear";

	public IReadOnlyCollection<string> KnownOptions { get; } = ["latest", "check", "clear"];

	public IReadOnlySet<string> ValuedOptions { get; } = new HashSet<string>();

	internal Func<(Installer Installer, IReadOnlyList<IEditorSetup> Editors)> Tools { get; init; } = RealTools;

	public int Run(CommandArgs args)
	{
		(Installer Installer, IReadOnlyList<IEditorSetup> Editors) tools;
		try
		{
			tools = Tools();
		}
		catch (MessageException exception)
		{
			return Fail(LspMessages.Unsupported(exception));
		}
		catch (Exception exception) when (SettingsStore.IsReadFailure(exception))
		{
			return Fail(SettingsStore.Default.UnreadableMessage(exception));
		}

		return args.Positional switch
		{
			["status"] => Status(tools.Installer, tools.Editors, args.Flag("latest"), args.Flag("check")).GetAwaiter().GetResult(),
			["install"] => Install(tools.Installer).GetAwaiter().GetResult(),
			["setup", ..] => Setup(tools.Installer, tools.Editors, args.Positional.Skip(1).ToList()).GetAwaiter().GetResult(),
			["folder", var id] when args.Flag("clear") => Folder(tools.Editors, id, null).GetAwaiter().GetResult(),
			["folder", var id, var path] => Folder(tools.Editors, id, path).GetAwaiter().GetResult(),
			_ => Fail($"Usage: lsp {Usage}"),
		};
	}

	private static async Task<int> Status(Installer installer, IReadOnlyList<IEditorSetup> editors, bool latest, bool check)
	{
		var overview = await Overview.Read(installer, editors, latest, check);
		Print(LspMessages.Status(overview.Server));

		Terminal.Line();
		foreach (var editor in overview.Editors)
			Print(LspMessages.Editor(editor));

		if (overview.ServerCheck is { } server)
			Print([new LspLine(server.Message, server.Working ? LspLevel.Info : LspLevel.Error)]);

		return overview.Server.Error is null && overview.ServerCheck is not { Working: false } ? 0 : 1;
	}

	private static async Task<int> Install(Installer installer)
	{
		var result = await installer.Install();
		Print(LspMessages.Install(result));

		return result.Success ? 0 : 1;
	}

	private static async Task<int> Setup(Installer installer, IReadOnlyList<IEditorSetup> editors, List<string> ids)
	{
		var chosen = Choose(editors, ids);
		if (chosen is null)
			return Fail(UnknownEditor(editors, ids.First(id => Find(editors, id) is null)));

		var outcome = await LspSetUp.Run(installer, chosen);
		Print(outcome.Lines);

		return outcome.Success ? 0 : 1;
	}

	private static async Task<int> Folder(IReadOnlyList<IEditorSetup> editors, string id, string? path)
	{
		if (Find(editors, id) is not { } editor)
			return Fail(UnknownEditor(editors, id));

		var result = path is null ? editor.ClearFolder() : await editor.SetFolder(path);
		if (!result.Success)
			return Fail(result.Message);

		Print([new LspLine(result.Message)]);

		return 0;
	}

	private static Message UnknownEditor(IReadOnlyList<IEditorSetup> editors, string id) =>
		Message.Of(MessageCode.LspUnknownEditor, id, string.Join(", ", editors.Select(e => e.Id)));

	private static List<IEditorSetup>? Choose(IReadOnlyList<IEditorSetup> editors, List<string> ids)
	{
		if (ids.Count == 0)
			return [.. editors.Where(editor => editor.IsDetected())];

		var named = ids.Select(id => Find(editors, id)).ToList();

		return named.Contains(null) ? null : [.. named.Distinct().Select(editor => editor!)];
	}

	private static IEditorSetup? Find(IReadOnlyList<IEditorSetup> editors, string id) =>
		editors.FirstOrDefault(editor => editor.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

	private static (Installer Installer, IReadOnlyList<IEditorSetup> Editors) RealTools()
	{
		var pasted = SettingsStore.Default.Read()?.GitHubToken;

		return (new Installer(CheckedRelease.SharedClient, () => GitHubToken.ForRequests(pasted)), EditorSetups.All(CheckedRelease.SharedClient));
	}

	private static void Print(IEnumerable<LspLine> lines)
	{
		foreach (var line in lines)
			Terminal.Line(Wording.Sentence(line.Message), line.Level switch
			{
				LspLevel.Warning => ConsoleColor.Yellow,
				LspLevel.Error => ConsoleColor.Red,
				_ => null,
			});
	}

	private static int Fail(Message message) => Fail(Wording.Sentence(message));

	private static int Fail(string text)
	{
		Terminal.Error(text);
		return 1;
	}
}
