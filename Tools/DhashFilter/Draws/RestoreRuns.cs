using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Tools.DhashFilter.Textures;

namespace ZZMI_Hub.Tools.DhashFilter.Draws;

internal static class RestoreRuns
{
	public static bool ComeEarly(IniSection root, IEnumerable<ScopedEntry> lines) =>
		lines.Any(line => TextureKeys.IsRestore(line.Entry) && !IsAtEnd(root, line));

	private static bool IsAtEnd(IniSection root, ScopedEntry restore) =>
		restore.Section == root
		&& !restore.IsConditional
		&& TextureKeys.IsPost(restore.Entry)
		&& !root.Walk().SkipWhile(line => line.Entry != restore.Entry).Skip(1).Any(MayRunLater);

	private static bool MayRunLater(ScopedEntry line) => line.Entry.Is("run") || TextureKeys.IsPostSlotLine(line.Entry);
}
