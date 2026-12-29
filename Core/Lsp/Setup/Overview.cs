using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Xxmi;

namespace ZZMI_Hub.Core.Lsp.Setup;

public sealed record Overview(Status Server, IReadOnlyList<EditorStatus> Editors, ServerCheck? ServerCheck = null)
{
	public static async Task<Overview> Read(
		Installer installer, IReadOnlyList<IEditorSetup> editors, bool checkLatest = false, bool checkServer = false,
		CancellationToken cancel = default)
	{
		var server = await installer.Status(checkLatest, cancel);
		var statuses = await Task.WhenAll(editors.Select(editor => editor.Status(server.InstalledVersion, cancel)));

		return new Overview(server, statuses, checkServer ? await installer.CheckServer(cancel) : null);
	}
}
