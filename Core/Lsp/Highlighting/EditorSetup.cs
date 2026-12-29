using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Core.Lsp.Highlighting;

internal sealed record HighlightingPlan(string Folder, PinnedFile File, string Target, string Obsolete, string ObsoleteSha256);

internal sealed record ClientSetup(IReadOnlyList<string> Changed, IReadOnlyList<Message> Notes);

internal abstract class EditorSetup(XxmiHost host, HttpClient client, SyntaxPins pins, string id, string name) : IEditorSetup
{
	protected XxmiHost Host { get; } = host;

	protected SyntaxPins Pins { get; } = pins;

	protected abstract IReadOnlyList<string> ProgramPaths { get; }

	public string Id => id;

	public string Name => name;

	public bool IsDetected() => Locate().Source != EditorSource.None;

	public Task<EditorStatus> Status(string? expectedClient, CancellationToken cancel = default)
	{
		var location = Locate();
		var custom = EditorFolders.Get(Host, id);
		if (location.Source == EditorSource.None)
			return Task.FromResult(EditorStatus.NotFound(id, name, custom));

		var plan = Plan(location);
		var state = HighlightingState(plan);

		return Task.FromResult(new EditorStatus(id, name, location.Source, location.Cli, ClientState(location, plan), state, custom));
	}

	public Task<EditorFolderResult> SetFolder(string folder, CancellationToken cancel = default)
	{
		if (Unsupported() is { } refusal)
			return Task.FromResult(EditorFolderResult.Failed(refusal));

		var full = Path.GetFullPath(folder);

		return EditorFolders.Set(Host, id, full, ProgramPaths, Writable(full), cancel, runProgram: false);
	}

	public EditorFolderResult ClearFolder() => EditorFolders.Clear(Host, id);

	public async Task<EditorSetupResult> Apply(XxmiInstall install, CancellationToken cancel = default)
	{
		var location = Locate();
		if (location.Source == EditorSource.None)
			return EditorSetupResult.Failed(Message.Of(MessageCode.LspEditorNotFound, name));

		try
		{
			var plan = Plan(location);
			var bytes = await plan.File.Load(client, install.CacheFolder, cancel);
			var written = Install(plan, bytes);
			DeleteObsolete(plan);
			var setup = SetUpClient(location, plan, install);

			return new EditorSetupResult(true, [.. written, .. setup.Changed], [], Notes: [Message.Of(MessageCode.LspRestartEditor, name), .. setup.Notes]);
		}
		catch (Exception exception) when (HighlightingFiles.IsRecoverable(exception, cancel))
		{
			return EditorSetupResult.Failed(Message.Of(MessageCode.LspEditorSetupFailed, name).Because(Message.From(exception)));
		}
	}

	protected virtual PieceState HighlightingState(HighlightingPlan plan) =>
		HighlightingFiles.State(Pins.Version, [(Path.Combine(plan.Folder, plan.Target), plan.File.Sha256)]);

	protected virtual IReadOnlyList<string> Install(HighlightingPlan plan, byte[] bytes)
	{
		var target = Path.Combine(plan.Folder, plan.Target);
		ManifestEntryWriter.Save(target, bytes);

		return [target];
	}

	private static void DeleteObsolete(HighlightingPlan plan)
	{
		var obsolete = Path.Combine(plan.Folder, plan.Obsolete);
		if (File.Exists(obsolete) && ReleaseChecksum.FileMatches(obsolete, plan.ObsoleteSha256))
			File.Delete(obsolete);
	}

	protected abstract PieceState ClientState(EditorLocation location, HighlightingPlan plan);

	protected abstract ClientSetup SetUpClient(EditorLocation location, HighlightingPlan plan, XxmiInstall install);

	protected virtual Message? Unsupported() => null;

	public bool IsSupported => Unsupported() is null;

	protected abstract EditorLocation Locate();

	protected abstract HighlightingPlan Plan(EditorLocation location);

	private IEnumerable<string> Writable(string folder)
	{
		yield return Plan(new EditorLocation(Path.Combine(folder, ProgramPaths[0]), EditorSource.CustomFolder)).Folder;
	}
}
