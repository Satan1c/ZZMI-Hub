using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Setup;

public sealed record LspOutcome(IReadOnlyList<LspLine> Lines, bool Success, bool Downloaded);

public static class LspSetUp
{
	public static async Task<LspOutcome> Run(
		Installer installer, IReadOnlyList<IEditorSetup> editors, CancellationToken cancel = default)
	{
		if (editors.Count == 0)
			return new LspOutcome([new LspLine(Message.Of(MessageCode.LspNoEditors))], true, false);

		List<LspLine> lines = [];
		var pending = await WithoutDoneEditors(installer, editors, lines, cancel);
		if (pending.Count == 0)
			return new LspOutcome(lines, true, false);

		var (installed, downloaded) = await installer.CachedOrInstall(cancel);
		lines.AddRange(Preparation(installed, downloaded));
		if (installed.Install is not { } install)
			return new LspOutcome(lines, false, downloaded);

		var success = true;
		foreach (var editor in pending)
		{
			var result = await editor.Apply(install, cancel);
			lines.AddRange(LspMessages.Setup(editor, result));
			success &= result.Success;
		}

		return new LspOutcome(lines, success, downloaded);
	}

	private static async Task<List<IEditorSetup>> WithoutDoneEditors(
		Installer installer, IReadOnlyList<IEditorSetup> editors, List<LspLine> lines, CancellationToken cancel)
	{
		var version = (await installer.Status(cancel: cancel)).InstalledVersion;
		if (version is null)
			return [.. editors];

		List<IEditorSetup> pending = [];
		foreach (var editor in editors)
		{
			if ((await editor.Status(version, cancel)).IsSetUp)
				lines.Add(new LspLine(Message.Of(MessageCode.LspEditorAlreadySetUp, editor.Id)));
			else
				pending.Add(editor);
		}

		return pending;
	}

	private static IEnumerable<LspLine> Preparation(InstallResult installed, bool downloaded)
	{
		if (downloaded)
			return [new LspLine(Message.Of(MessageCode.LspInstallingFirst)), .. LspMessages.Install(installed)];

		return installed.Success
			? []
			: [new LspLine(Message.Of(MessageCode.LspRestoreFailed).Because(installed.Error!), LspLevel.Error)];
	}
}
