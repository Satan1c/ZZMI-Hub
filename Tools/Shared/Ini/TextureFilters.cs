using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.Shared.Ini;

public static partial class TextureFilters
{
	[GeneratedRegex($"^{SlotPatterns.TextureFilter}$", RegexOptions.IgnoreCase)]
	private static partial Regex KeyRegex();

	public static bool IsLine(IniEntry entry) => KeyRegex().IsMatch(entry.Key);
}
