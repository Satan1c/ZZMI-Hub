using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Xxmi;

namespace ZZMI_Hub.Core.Lsp.Editors;

public interface IEditorSetup
{
	string Id { get; }

	string Name { get; }

	bool IsSupported => true;

	bool IsDetected();

	Task<EditorStatus> Status(string? expectedClient, CancellationToken cancel = default);

	Task<EditorFolderResult> SetFolder(string folder, CancellationToken cancel = default);

	EditorFolderResult ClearFolder();

	Task<EditorSetupResult> Apply(XxmiInstall install, CancellationToken cancel = default);
}
