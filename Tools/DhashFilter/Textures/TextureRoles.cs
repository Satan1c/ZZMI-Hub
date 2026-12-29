using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Identification.Textures;

namespace ZZMI_Hub.Tools.DhashFilter.Textures;

internal static partial class TextureRoles
{
	[GeneratedRegex(@"(?:(?<role>Diffuse)(?:Map)?|(?<role>NormalMap|LightMap|MaterialMap))[._ -]?\d*$")]
	private static partial Regex LastWordRegex();

	[GeneratedRegex("Diffuse|NormalMap|LightMap|MaterialMap|Glow", RegexOptions.IgnoreCase)]
	private static partial Regex AnyWordRegex();

	public static string? Of(ModContext holder, IniEntry line)
	{
		var resource = ModAnalysis.ResourceName(line.ValueCode);
		if (IniSectionKinds.Classify(resource) != IniSectionKind.Resource)
			return null;

		return TextureKeys.SlotFixName(line) is { } name
			? MainSlots.All.FirstOrDefault(slot => slot.Equals(name, StringComparison.OrdinalIgnoreCase))
			: OfResource(holder, resource);
	}

	private static string? OfResource(ModContext holder, string resource)
	{
		var file = holder.NamespaceAnalysis.ResourceNamed(resource)?.FileName;
		var said = new[] { InName(resource), DumpTextureName.Parse(file)?.Slot }.OfType<string>().Distinct().ToList();

		return said is [var role] ? role : null;
	}

	private static string? InName(string resource) =>
		LastWordRegex().Match(resource) is { Success: true } match && AnyWordRegex().Count(resource) == 1
			? match.Groups["role"].Value
			: null;
}
