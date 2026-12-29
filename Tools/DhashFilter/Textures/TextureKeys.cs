using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.DhashFilter.Calls;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.DhashFilter.Textures;

internal static partial class TextureKeys
{
	public const string FilterPrefix = "Filter";
	public const string SnapshotRun = "SnapshotInitialTextures";
	public const string RestoreRun = "RestoreInitialTextures";

	[GeneratedRegex(@"^Resource\\ZZMI\\(?<name>[^\\]+)$", RegexOptions.IgnoreCase)]
	private static partial Regex SlotFixRegex();

	[GeneratedRegex(@"^ps-t\d+$", RegexOptions.IgnoreCase)]
	private static partial Regex RegisterRegex();

	public static string FilterBinding(string filter) => $"ps-t[{filter}]";

	public static bool IsPost(IniEntry entry) => entry.Modifiers.Contains("post", StringComparer.OrdinalIgnoreCase);

	public static bool IsPre(IniEntry entry) => entry.Modifiers.Contains("pre", StringComparer.OrdinalIgnoreCase);

	public static bool IsSnapshot(IniEntry entry) =>
		entry.Is("run") && !IsPost(entry) && entry.ValueCode.Trim().Equals(SnapshotRun, StringComparison.OrdinalIgnoreCase);

	public static bool IsRestore(IniEntry entry) =>
		entry.Is("run") && entry.ValueCode.Trim().Equals(RestoreRun, StringComparison.OrdinalIgnoreCase);

	public static string? SlotFixName(IniEntry entry) =>
		SlotFixRegex().Match(entry.Key) is { Success: true } match ? match.Groups["name"].Value : null;

	public static bool IsSlotFixLine(IniEntry entry) => SlotFixName(entry) is not null;

	public static bool IsFixedSlotLine(IniEntry entry) => IsRegister(entry) && !IniNodes.IsNull(entry.Value);

	public static bool IsTextureLine(IniEntry entry) => IsSlotFixLine(entry) || IsFixedSlotLine(entry);

	public static bool IsPostSlotLine(IniEntry entry) => RegisterRegex().IsMatch(entry.Key) && IsPost(entry);

	public static bool BindsSlot(IniEntry entry) =>
		RegisterRegex().IsMatch(entry.Key)
		|| (entry.Is("checktextureoverride") && RegisterRegex().IsMatch(entry.ValueCode.Trim()))
		|| (entry.Is("run") && BuiltInRuns.MayBind(entry.ValueCode.Trim()));

	private static bool IsRegister(IniEntry entry) => RegisterRegex().IsMatch(entry.Key) && !IsPost(entry);
}
