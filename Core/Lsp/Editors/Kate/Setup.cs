using ZZMI_Hub.Core.Lsp.Highlighting;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors.Kate;

internal sealed class KateSetup(XxmiHost host, HttpClient client, SyntaxPins pins) : IEditorSetup
{
	private readonly ManifestEditorSetup _client = new(host, client, "kate", "Kate", "kate", new KateSyntax(host, pins).Manages);
	private readonly KateSyntax _syntax = new(host, pins);

	public string Id => _client.Id;

	public string Name => _client.Name;

	public bool IsDetected() => _client.IsDetected();

	public async Task<EditorStatus> Status(string? expectedClient, CancellationToken cancel = default)
	{
		var status = await _client.Status(expectedClient, cancel);

		return status.Found ? status with { Highlighting = _syntax.State() } : status;
	}

	public Task<EditorFolderResult> SetFolder(string folder, CancellationToken cancel = default) => _client.SetFolder(folder, cancel);

	public EditorFolderResult ClearFolder() => _client.ClearFolder();

	public async Task<EditorSetupResult> Apply(XxmiInstall install, CancellationToken cancel = default)
	{
		var result = await _client.Apply(install, cancel);

		return result.Success ? await WithHighlighting(result, install, cancel) : result;
	}

	private async Task<EditorSetupResult> WithHighlighting(EditorSetupResult result, XxmiInstall install, CancellationToken cancel)
	{
		try
		{
			var zip = await pins.Kate.Load(client, install.CacheFolder, cancel);
			var written = _syntax.Install(zip);

			return result with { Changed = [.. result.Changed, .. written], Notes = [Message.Of(MessageCode.LspRestartEditor, Name)] };
		}
		catch (Exception exception) when (HighlightingFiles.IsRecoverable(exception, cancel))
		{
			var failed = Message.Of(MessageCode.LspHighlightingFailed, Name, pins.Kate.Name).Because(Message.From(exception));

			return result with { Warnings = result.Warnings.Append(failed).ToList() };
		}
	}
}
