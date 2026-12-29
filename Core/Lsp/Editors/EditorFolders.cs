using System.Diagnostics;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Core.Lsp.Editors;

internal static class EditorFolders
{
	public static string? Get(XxmiHost host, string id)
	{
		try
		{
			return host.Settings.Read()?.EditorFolders.GetValueOrDefault(id) is { Length: > 0 } folder ? folder : null;
		}
		catch (Exception exception) when (SettingsStore.IsReadFailure(exception))
		{
			Trace.TraceWarning($"Settings not read from {host.Settings.Path}: {exception.Message}");
			return null;
		}
	}

	public static EditorLocation? Custom(XxmiHost host, string id, IReadOnlyList<string> cliPaths) =>
		Get(host, id) is { } folder && FindCli(folder, cliPaths) is { } cli ? new EditorLocation(cli, EditorSource.CustomFolder) : null;

	public static async Task<EditorFolderResult> Set(
		XxmiHost host, string id, string folder, IReadOnlyList<string> cliPaths, IEnumerable<string> writable, CancellationToken cancel,
		bool runProgram = true)
	{
		var problem = await Problem(host, folder, cliPaths, writable, runProgram, cancel);

		return problem is null ? Save(host, id, folder) : EditorFolderResult.Failed(problem);
	}

	public static EditorFolderResult Clear(XxmiHost host, string id) => Save(host, id, null);

	private static async Task<Message?> Problem(
		XxmiHost host, string folder, IReadOnlyList<string> cliPaths, IEnumerable<string> writable, bool runProgram, CancellationToken cancel)
	{
		if (!Directory.Exists(folder))
			return Message.Of(MessageCode.PathMissing, folder);

		if (FindCli(folder, cliPaths) is not { } cli)
			return Message.Of(MessageCode.LspFolderNoCli, folder, cliPaths[0]);

		return (runProgram ? await EditorProbe.CliRuns(host, cli, cancel) : null) ?? writable.Select(EditorProbe.Writable).FirstOrDefault(problem => problem is not null);
	}

	private static string? FindCli(string folder, IEnumerable<string> cliPaths) =>
		cliPaths.Select(path => Path.Combine(folder, path)).FirstOrDefault(File.Exists);

	private static EditorFolderResult Save(XxmiHost host, string id, string? folder)
	{
		var directory = Path.GetDirectoryName(Path.GetFullPath(host.Settings.Path))!;
		if (!Directory.Exists(directory))
			return folder is null ? Cleared(id) : EditorFolderResult.Failed(Message.Of(MessageCode.LspSettingsFolderMissing, directory));

		HubSettings settings;
		try
		{
			settings = host.Settings.Load();
		}
		catch (Exception exception) when (SettingsStore.IsReadFailure(exception))
		{
			return EditorFolderResult.Failed(host.Settings.UnreadableMessage(exception));
		}

		if (folder is null)
			settings.EditorFolders.Remove(id);
		else
			settings.EditorFolders[id] = folder;

		try
		{
			host.Settings.Save(settings);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return EditorFolderResult.Failed(Message.Of(MessageCode.CouldNotWrite, host.Settings.Path).Because(Message.From(exception)));
		}

		return folder is null ? Cleared(id) : new EditorFolderResult(true, Message.Of(MessageCode.LspFolderSet, id, folder));
	}

	private static EditorFolderResult Cleared(string id) => new(true, Message.Of(MessageCode.LspFolderCleared, id));
}
