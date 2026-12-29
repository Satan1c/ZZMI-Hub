using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Setup;

public enum LspLevel
{
	Info,
	Warning,
	Error,
}

public readonly record struct LspLine(Message Message, LspLevel Level = LspLevel.Info);

public static class LspMessages
{
	public static IReadOnlyList<LspLine> Status(Status status)
	{
		List<LspLine> lines =
		[
			new(Installed(status)),
			new(Message.Of(status.OnPath ? MessageCode.LspOnPath : MessageCode.LspNotOnPath)),
		];

		if (status.LatestVersion is { } latest)
		{
			lines.Add(new(Message.Of(MessageCode.LspLatest, latest)));
			lines.Add(new(UpdateAvailable(status) ? Message.Of(MessageCode.LspUpdateAvailable, latest) : Message.Of(MessageCode.LspUpToDate)));
		}

		if (status.Error is { } error)
			lines.Add(new(Message.Of(MessageCode.LspLatestFailed).Because(error), LspLevel.Warning));

		return lines;
	}

	public static bool UpdateAvailable(Status status) =>
		status.Installed && status.LatestVersion is { } latest && status.InstalledVersion != latest;

	public static LspLine Editor(IEditorSetup editor, bool detected) =>
		new(Message.Of(detected ? MessageCode.LspEditorDetected : MessageCode.LspEditorNotDetected, editor.Id, editor.Name));

	public static IReadOnlyList<LspLine> Editor(EditorStatus status) => Editor(status, named: true);

	public static IReadOnlyList<LspLine> EditorRow(EditorStatus status) => Editor(status, named: false);

	public static IReadOnlyList<LspLine> Install(InstallResult result)
	{
		if (!result.Success)
			return [new(Message.Of(MessageCode.LspInstallFailed).Because(result.Error!), LspLevel.Error)];

		return
		[
			new(Message.Of(MessageCode.LspInstalled, result.Install!.Version, result.Install.ServerPath)),
			.. result.Warnings.Select(warning => new LspLine(warning, LspLevel.Warning)),
		];
	}

	public static IReadOnlyList<LspLine> Setup(IEditorSetup editor, EditorSetupResult result)
	{
		if (!result.Success)
			return [new(Message.Of(MessageCode.LspEditorFailed, editor.Id).Because(result.Error!), LspLevel.Error)];

		return
		[
			new(Message.Of(MessageCode.LspEditorSetUp, editor.Id, string.Join(", ", result.Changed))),
			.. result.Warnings.Select(warning => new LspLine(Message.Of(MessageCode.LspEditorWarning, editor.Id).Because(warning), LspLevel.Warning)),
			.. (result.Notes ?? []).Select(note => new LspLine(note)),
		];
	}

	public static Message Unsupported(MessageException reason) =>
		Message.Of(MessageCode.LspUnsupported).Because(reason.Payload);

	private static IReadOnlyList<LspLine> Editor(EditorStatus status, bool named)
	{
		var voice = new Voice(status, named);

		if (!status.Found)
			return [new(voice.Found(new(MessageCode.LspEditorNotDetected, MessageCode.LspRowNotDetected)))];

		return [new(Found(voice)), .. Piece(voice, "client", status.Client), .. Piece(voice, "highlighting", status.Highlighting)];
	}

	private static Message Found(Voice voice) => voice.Status.Source switch
	{
		EditorSource.Path => voice.Found(new(MessageCode.LspEditorOnPath, MessageCode.LspRowOnPath), voice.Status.Cli!),
		EditorSource.CustomFolder => voice.Found(new(MessageCode.LspEditorInFolder, MessageCode.LspRowInFolder), voice.Status.Cli!),
		_ => voice.Found(new(MessageCode.LspEditorDetected, MessageCode.LspRowDetected)),
	};

	private static IEnumerable<LspLine> Piece(Voice voice, string what, PieceState state)
	{
		var installed = state.Installed ?? "unversioned";

		return state.Kind switch
		{
			PieceKind.Missing => [new LspLine(voice.Piece(new(MessageCode.LspPieceMissing, MessageCode.LspRowPieceMissing), what), LspLevel.Warning)],
			PieceKind.Installed => [new LspLine(voice.Piece(new(MessageCode.LspPieceInstalled, MessageCode.LspRowPieceInstalled), what, installed))],
			PieceKind.Outdated => [new LspLine(voice.Piece(new(MessageCode.LspPieceOutdated, MessageCode.LspRowPieceOutdated), what, installed, state.Expected!), LspLevel.Warning)],
			_ => [],
		};
	}

	private readonly record struct Codes(MessageCode WithEditor, MessageCode Row);

	private readonly record struct Voice(EditorStatus Status, bool Named)
	{
		public Message Found(Codes codes, params object[] rest) => Say(codes, Named ? [Status.Id, Status.Name] : [], rest);

		public Message Piece(Codes codes, params object[] rest) => Say(codes, Named ? [Status.Id] : [], rest);

		private Message Say(Codes codes, string[] lead, object[] rest) =>
			Message.Of(Named ? codes.WithEditor : codes.Row, [.. lead, .. rest]);
	}

	private static Message Installed(Status status) => !status.Installed
		? Message.Of(MessageCode.LspServerMissing, status.ServerPath)
		: status.InstalledVersion is { } version
			? Message.Of(MessageCode.LspServerInstalled, version, status.ServerPath)
			: Message.Of(MessageCode.LspServerVersionUnknown, status.ServerPath);
}
