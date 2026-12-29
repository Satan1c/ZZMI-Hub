using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Hidden;

internal static class HiddenComponents
{
	private static readonly string[] VertexSuffixes = ["Texcoord", "Position"];

	public static List<HiddenComponent> Find(ModContext mod)
	{
		var overrides = mod.Analysis.Overrides;
		var found = new List<HiddenComponent>();

		foreach (var blend in overrides.Where(ComponentBlend.IsBlend))
		{
			var owned = overrides.Where(o => ComponentBlend.OwnerOf(overrides, o) == blend).ToList();
			var parts = owned.Where(IsPart).ToList();
			var hidden = parts.Where(part => HiddenParts.IsHidden(mod, part)).ToList();

			if (hidden.Count == 0)
				continue;

			found.Add(hidden.Count == parts.Count ? WholeComponent(mod, blend, owned, parts) : HiddenPartsOf(mod, hidden, parts));
		}

		var loose = overrides.Where(o => !ComponentBlend.IsBlend(o) && IsPart(o) && ComponentBlend.OwnerOf(overrides, o) is null).ToList();
		var looseHidden = loose.Where(part => HiddenParts.IsHidden(mod, part)).ToList();

		if (looseHidden.Count > 0)
			found.Add(HiddenPartsOf(mod, looseHidden, loose));

		return found;
	}

	private static HiddenComponent WholeComponent(ModContext mod, OverrideInfo blend, List<OverrideInfo> owned, List<OverrideInfo> parts)
	{
		var sections = parts.Select(part => part.Section).ToList();

		return new HiddenComponent([blend.Section], sections, [.. Vertices(blend, owned.Except(parts))], HiddenTextures.Owned(mod, sections, []));
	}

	private static HiddenComponent HiddenPartsOf(ModContext mod, List<OverrideInfo> hidden, List<OverrideInfo> parts)
	{
		var sections = hidden.Select(part => part.Section).ToList();

		return new HiddenComponent([], sections, [], HiddenTextures.Owned(mod, sections, parts.Except(hidden).Select(part => part.Section)));
	}

	public static bool AreHidden(ModContext mod, IReadOnlyCollection<IniSection> sections)
	{
		var parts = mod.Analysis.Overrides.Where(o => sections.Contains(o.Section) && IsPart(o)).ToList();

		return HiddenParts.AllHidden(mod, parts);
	}

	private static bool IsPart(OverrideInfo info) =>
		info.InSlot("ib").Any() || info.PartRefs.Count > 0 && !ComponentBlend.IsBlendOfPart(info);

	private static IEnumerable<IniSection> Vertices(OverrideInfo blend, IEnumerable<OverrideInfo> others)
	{
		var names = VertexSuffixes.Select(suffix => ComponentBlend.ComponentName(blend) + suffix).ToList();

		return others.Select(o => o.Section).Where(section => names.Any(section.Is));
	}
}
