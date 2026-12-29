using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Setup;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Lsp.Support;

internal sealed class Machine : IDisposable
{
	private readonly TempFolder _root = new();
	private readonly Dictionary<string, FakeProgram> _programs = [];
	private readonly List<string> _runs = [];
	private readonly XxmiHost _host;

	public Machine(string os = Platform.Linux, string arch = "x64", SyntaxFiles? syntax = null, bool realPrograms = false, string user = "local")
	{
		Platform = new Platform(os, arch);
		_host = new XxmiHost(Platform, Folder("home"), Folder(user), Path.Combine(_root.Path, "cache"));
		Variables["APPDATA"] = Folder("roaming");
		SettingsPath = Path.Combine(Folder("settings"), "settings.json");

		if (realPrograms)
			LspInternals.WaitPatiently(_host);
		else
			LspInternals.RunProgramsWith(_host, Run);
		LspInternals.FindProgramsWith(_host, OnPath, name => Registered.GetValueOrDefault(name));
		LspInternals.PlaceIn(_host, Folder("system"), SettingsPath, name => Variables.GetValueOrDefault(name));
		if (Platform.IsWindows)
			LspInternals.ReplacePathSetup(_host, host => Message.Of(MessageCode.LspPathAdded, host.InstallFolder));

		Syntax = syntax ?? new SyntaxFiles();
		Syntax.Publish(Web);
		Installer = LspInternals.Installer(Web.Client, _host);
		Editors = LspInternals.Editors(_host, Web.Client, Syntax);
	}

	public Platform Platform { get; }

	public SyntaxFiles Syntax { get; }

	public FakeGitHub Web { get; } = new();

	public Dictionary<string, string> Variables { get; } = [];

	public Dictionary<string, string> Registered { get; } = [];

	public string SettingsPath { get; }

	public string Home => _host.Home;

	public string LocalAppData => _host.LocalAppData;

	public string AppData => Variables["APPDATA"];

	public string System => Path.Combine(_root.Path, "system");

	public string ServerPath => _host.ServerPath;

	public Installer Installer { get; }

	public IReadOnlyList<IEditorSetup> Editors { get; }

	public FakeProgram? Server { get; set; }

	public IReadOnlyList<string> Runs => _runs;

	private static CancellationToken Cancel => TestContext.Current.CancellationToken;

	public void Dispose() => _root.Dispose();

	public string Folder(params string[] names) => Directory.CreateDirectory(Path.Combine([_root.Path, .. names])).FullName;

	public static void Write(string path, string text)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, text);
	}

	public string AddProgram(string path, FakeProgram? program = null)
	{
		path = Path.GetFullPath(path);

		Write(path, "program");
		_programs[path] = program ?? ((_, _) => ProgramAnswer.Ok);

		return path;
	}

	public string AddToPath(string name, FakeProgram? program = null) => AddProgram(Path.Combine(_root.Path, "path", name), program);

	public FakeVsCode AddVsCode(string command = "code", string folder = ".vscode")
	{
		var editor = new FakeVsCode(Path.Combine(Home, folder, "extensions"));
		AddToPath(command, editor.Answer);

		return editor;
	}

	public void Publish(string version = XxmiRelease.Version) =>
		XxmiRelease.Publish(Web, Platform, version, XxmiRelease.Files(Platform, version));

	public Task<InstallResult> Install() => Installer.Install(Cancel);

	public async Task InstallRelease(string version = XxmiRelease.Version)
	{
		Publish(version);
		await Installer.LatestVersion(Cancel);

		var result = await Install();

		Assert.True(result.Success, result.Error?.ToString());
	}

	public Task<Status> ServerStatus(bool checkLatest = false) => Installer.Status(checkLatest, Cancel);

	public Task<ServerCheck> CheckServer() => Installer.CheckServer(Cancel);

	public IEditorSetup Editor(string id) => Editors.Single(editor => editor.Id == id);

	public Task<LspOutcome> SetUp(params string[] editors) => LspSetUp.Run(Installer, [.. editors.Select(Editor)], Cancel);

	public async Task<EditorSetupResult> Apply(string editor) =>
		await Editor(editor).Apply(await Installer.Cached(Cancel) ?? throw new InvalidOperationException("No release is installed."), Cancel);

	public async Task<EditorStatus> Status(string editor)
	{
		var server = await ServerStatus();

		return await Editor(editor).Status(server.InstalledVersion, Cancel);
	}

	public Task<EditorFolderResult> ChooseFolder(string editor, string folder) => Editor(editor).SetFolder(folder, Cancel);

	private ProgramAnswer Run(string program, IReadOnlyList<string> arguments, byte[] input)
	{
		lock (_runs)
			_runs.Add(program + " " + string.Join(' ', arguments));

		if (_programs.TryGetValue(program, out var known))
			return known(arguments, input);

		if (program != ServerPath || !File.Exists(program))
			return new ProgramAnswer(-1, Error: $"{program} did not start.");

		return Server?.Invoke(arguments, input) ?? FakeServer.Answer(File.ReadAllText(program), arguments, input);
	}

	private string? OnPath(string name) => _programs.Keys.FirstOrDefault(program =>
		Path.GetDirectoryName(program) == Path.Combine(_root.Path, "path") && Path.GetFileNameWithoutExtension(program) == name);
}
