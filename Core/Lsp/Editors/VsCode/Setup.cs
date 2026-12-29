using ZZMI_Hub.Core.Lsp.Highlighting;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors.VsCode;

internal sealed class VsCodeSetup(XxmiHost host, string id, string name, string command,
	Func<string, CancellationToken, Task<string>> downloadHighlighting) : IEditorSetup
{
	private const string ClientExtension = "xxmi-lang.xxmi-lang";
	private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);

	public string Id => id;

	public string Name => name;

	public bool IsDetected() => Cli() is not null;

	public async Task<EditorStatus> Status(string? expectedClient, CancellationToken cancel = default)
	{
		var location = Locate();
		if (location.Cli is not { } cli)
			return EditorStatus.NotFound(id, name, EditorFolders.Get(host, id));

		var listed = await ListExtensions(cli, cancel);
		var custom = EditorFolders.Get(host, id);
		var extensions = ExtensionsFolder(location.Source == EditorSource.CustomFolder ? custom : null);

		return new EditorStatus(
			id, name, location.Source, cli, ClientState(listed, expectedClient), HighlightingState(listed, extensions), custom);
	}

	public Task<EditorFolderResult> SetFolder(string folder, CancellationToken cancel = default)
	{
		var full = Path.GetFullPath(folder);

		return EditorFolders.Set(host, id, full, CliPaths(), [ExtensionsFolder(full)], cancel);
	}

	public EditorFolderResult ClearFolder() => EditorFolders.Clear(host, id);

	public async Task<EditorSetupResult> Apply(XxmiInstall install, CancellationToken cancel = default)
	{
		if (Cli() is not { } cli)
			return EditorSetupResult.Failed(Message.Of(MessageCode.LspEditorNotFound, name));

		var extension = await host.Run(cli, ["--install-extension", install.VsixPath, "--force"], Timeout, cancel);
		if (!extension.Succeeded)
			return EditorSetupResult.Failed(Message.Of(MessageCode.LspExtensionFailed, name).Because(extension.Detail));

		var warning = await InstallHighlighting(cli, install.CacheFolder, cancel);

		return new EditorSetupResult(true, [install.VsixPath], warning is null ? [] : [warning]);
	}

	private async Task<Message?> InstallHighlighting(string cli, string cacheFolder, CancellationToken cancel)
	{
		try
		{
			var vsix = await downloadHighlighting(cacheFolder, cancel);
			var result = await host.Run(cli, ["--install-extension", vsix], Timeout, cancel);

			return result.Succeeded ? null : HighlightingFailed(result.Detail);
		}
		catch (Exception exception) when (HighlightingFiles.IsRecoverable(exception, cancel))
		{
			return HighlightingFailed(Message.From(exception));
		}
	}

	private Message HighlightingFailed(Message? cause) =>
		Message.Of(MessageCode.LspHighlightingFailed, name, XxmiHighlighting.Extension) with { Cause = cause };

	private string? Cli() => Locate().Cli;

	private EditorLocation Locate() =>
		EditorFolders.Custom(host, id, CliPaths()) ?? EditorLocation.OnPath(host.FindExecutable(command) ?? DefaultInstall());

	private string[] CliPaths() => host.Platform.IsWindows
		? [Path.Combine("bin", command + ".cmd")]
		: [Path.Combine("bin", command), Path.Combine("Contents", "Resources", "app", "bin", command)];

	private async Task<Dictionary<string, string>> ListExtensions(string cli, CancellationToken cancel)
	{
		var result = await host.Run(cli, ["--list-extensions", "--show-versions"], Timeout, cancel);
		var listed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (!result.Succeeded)
			return listed;

		foreach (var line in result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
			if (line.LastIndexOf('@') is > 0 and var at)
				listed[line[..at]] = line[(at + 1)..];

		return listed;
	}

	private static PieceState ClientState(Dictionary<string, string> listed, string? expected) =>
		listed.TryGetValue(ClientExtension, out var version) ? PieceState.Versioned(version, expected) : PieceState.Missing;

	private static PieceState HighlightingState(Dictionary<string, string> listed, string extensionsFolder)
	{
		if (!listed.TryGetValue(XxmiHighlighting.Extension, out var version))
			return PieceState.Missing;

		var state = PieceState.Versioned(version, XxmiHighlighting.Version);

		return state.Kind == PieceKind.Installed && !HasGrammar(extensionsFolder, version) ? PieceState.Missing : state;
	}

	private static bool HasGrammar(string folder, string version)
	{
		var prefix = $"{XxmiHighlighting.Extension}-{version}";

		return Directory.Exists(folder) && new DirectoryInfo(folder).EnumerateDirectories()
			.Where(directory => directory.Name.Equals(prefix, StringComparison.OrdinalIgnoreCase)
				|| directory.Name.StartsWith(prefix + "-", StringComparison.OrdinalIgnoreCase))
			.Any(directory => XxmiGrammar.IsContributed(Path.Combine(directory.FullName, "package.json")));
	}

	private string ExtensionsFolder(string? installFolder)
	{
		if (installFolder is not null && Directory.Exists(Path.Combine(installFolder, "data")))
			return Path.Combine(installFolder, "data", "extensions");

		return Path.Combine(host.Home, command switch
		{
			"code" => ".vscode",
			"code-insiders" => ".vscode-insiders",
			_ => ".vscode-oss",
		}, "extensions");
	}

	private string? DefaultInstall()
	{
		var path = Path.Combine(host.LocalAppData, "Programs", "Microsoft VS Code", "bin", "code.cmd");

		return host.Platform.IsWindows && command == "code" && File.Exists(path) ? path : null;
	}
}
