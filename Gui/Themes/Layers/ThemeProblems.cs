using System.Text.Json;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes.Format;

namespace ZZMI_Hub.Gui.Themes.Layers;

internal static class ThemeProblems
{
	public static bool IsReadFailure(Exception exception) =>
		exception is JsonException or IOException or UnauthorizedAccessException;

	public static Message Unread(string path, Exception exception) =>
		Message.Of(exception is JsonException ? MessageCode.NotValid : MessageCode.CouldNotRead, path).Because(Message.From(exception));

	public static Message? UnsupportedFormat(int format) => format.CompareTo(ThemeManifest.CurrentFormat) switch
	{
		> 0 => Message.Of(MessageCode.FormatTooNew, format, ThemeManifest.CurrentFormat),
		< 0 => Message.Of(MessageCode.FormatTooOld, format, ThemeManifest.CurrentFormat),
		_ => null,
	};

	public static Message? UnsupportedKind(ThemeManifest manifest) => manifest.Kind switch
	{
		ThemeManifest.ThemeKind => null,
		ThemeManifest.OverlayKind => Message.Of(MessageCode.ThemeIsOverlay, manifest.Id),
		_ => Message.Of(MessageCode.ThemeKindUnknown, manifest.Kind),
	};
}
