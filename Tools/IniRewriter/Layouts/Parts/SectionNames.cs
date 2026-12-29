using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;

internal static class SectionNames
{
	public static string For(IniDocument ini, IniSection source, PartSnapshot part)
	{
		return Unique(ini, Stem(source.Name) + part.Class);
	}

	public static string ForBlend(IniSection source, string? partClass, bool isOnlyPart)
	{
		var stem = Stem(source.Name);
		if (partClass is not null && isOnlyPart && stem.EndsWith(partClass, StringComparison.Ordinal))
			stem = stem[..^partClass.Length].TrimEnd();
		else if (partClass is not null && !isOnlyPart && stem != source.Name)
			stem += partClass;

		return stem + (stem.Contains(' ') ? " Blend" : "Blend");
	}

	public static string Unique(IniDocument ini, string name)
	{
		var unique = name;
		for (var suffix = 2; ini.Find(unique) is not null; suffix++)
			unique = name + suffix;

		return unique;
	}

	private static string Stem(string name) => name.EndsWith("IB", StringComparison.OrdinalIgnoreCase) ? name[..^2].TrimEnd() : name;
}
