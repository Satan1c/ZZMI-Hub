using ZZMI_Hub.Core.Lsp.Editors.Kate;
using ZZMI_Hub.Core.Lsp.Editors.NotepadPlus;
using ZZMI_Hub.Core.Lsp.Editors.Sublime;
using ZZMI_Hub.Core.Lsp.Editors.VsCode;
using ZZMI_Hub.Core.Lsp.Highlighting;
using ZZMI_Hub.Core.Lsp.Xxmi;

namespace ZZMI_Hub.Core.Lsp.Editors;

public static class EditorSetups
{
	public static IReadOnlyList<IEditorSetup> All(HttpClient client) => All(client, XxmiHost.Current());

	internal static IReadOnlyList<IEditorSetup> All(HttpClient client, XxmiHost host)
	{
		var highlighting = new XxmiHighlighting(client);

		return
		[
			new VsCodeSetup(host, "vscode", "Visual Studio Code", "code", highlighting.Download),
			new VsCodeSetup(host, "vscode-insiders", "Visual Studio Code Insiders", "code-insiders", highlighting.Download),
			new VsCodeSetup(host, "vscodium", "VSCodium", "codium", highlighting.Download),
			new ManifestEditorSetup(host, client, "neovim", "Neovim", "nvim"),
			new KateSetup(host, client, SyntaxPins.Default),
			new SublimeSetup(host, client, SyntaxPins.Default),
			new NotepadPlusSetup(host, client, SyntaxPins.Default),
		];
	}
}
