using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Core.Lsp.Highlighting;

internal static class HighlightingFiles
{
	public static PieceState State(string version, IReadOnlyList<(string Path, string Sha256)> files)
	{
		var present = files.Count(file => File.Exists(file.Path));
		if (present == 0)
			return PieceState.Missing;

		return present == files.Count && files.All(file => ReleaseChecksum.FileMatches(file.Path, file.Sha256))
			? PieceState.Present(version)
			: new PieceState(PieceKind.Outdated, null, version);
	}

	public static bool IsRecoverable(Exception exception, CancellationToken cancel) =>
		exception is HttpRequestException or IOException or UnauthorizedAccessException or InvalidDataException or MessageException
		|| exception is OperationCanceledException && !cancel.IsCancellationRequested;
}
