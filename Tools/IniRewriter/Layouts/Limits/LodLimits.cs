using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Limits;

internal static class LodLimits
{
	public static IEnumerable<IniSection> Of(IniDocument ini, ComponentSections component)
	{
		var hashes = component.Match.Character.Lods
			.SelectMany(level => level.Components)
			.Where(c => c.Name.Equals(component.Match.Component, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.Draw))
			.Select(c => c.Draw!)
			.ToHashSet(StringComparer.OrdinalIgnoreCase);

		return ini.OfKind(IniSectionKind.TextureOverride).Where(s => s.Setting("hash") is { } hash && hashes.Contains(hash.Trim()));
	}
}
