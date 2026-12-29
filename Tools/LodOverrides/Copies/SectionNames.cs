using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;

namespace ZZMI_Hub.Tools.LodOverrides.Copies;

internal static partial class SectionNames
{
	[GeneratedRegex(@"(\s*)LoD\d+$", RegexOptions.IgnoreCase)]
	private static partial Regex LevelMarker();

	public static string LodCopy(string original, int level) => LodCopyPrefix(original) + level;

	public static string LodCopyPrefix(string original) =>
		LevelMarker().IsMatch(original) ? LevelMarker().Replace(original, "$1LoD") : original + "LoD";

	public static string Unique(IniDocument ini, string name, string separator = "") => Unique([ini], name, separator);

	public static string Unique(IReadOnlyList<IniDocument> inis, string name, string separator = "")
	{
		var unique = name;
		for (var i = 2; inis.Any(ini => ini.Find(unique) is not null); i++)
			unique = $"{name}{separator}{i}";

		return unique;
	}
}
