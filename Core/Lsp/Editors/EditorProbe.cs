using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors;

internal static class EditorProbe
{
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

	public static async Task<Message?> CliRuns(XxmiHost host, string cli, CancellationToken cancel)
	{
		var result = await host.Run(cli, ["--version"], Timeout, cancel);

		return result.Succeeded ? null : Message.Of(MessageCode.LspCliWontRun, cli).Because(result.Detail);
	}

	public static Message? Writable(string folder)
	{
		var existing = new DirectoryInfo(folder);
		while (!existing.Exists && existing.Parent is { } parent)
			existing = parent;

		return Folders.IsWritable(existing.FullName) ? null : Message.Of(MessageCode.LspFolderNotWritable, folder);
	}
}
