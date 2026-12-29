using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.SlotFix.Overrides;

internal static class StaleTextures
{
	public static void Add(ModContext mod, ModFingerprint fingerprint, ComponentSections component)
	{
		var older = Older(component.Match);
		var drawn = DrawnClasses(mod, component);
		var stale = fingerprint.Overrides
			.Where(o => o.Ref.Kind == HashKind.Texture && mod.Ini.Sections.Contains(o.Override.Section))
			.Select(o => o.Override.Section)
			.Where(section => component.Textures.All(t => t.Section != section));

		foreach (var section in stale.ToList())
		{
			foreach (var part in component.Source.Parts.Where(p => drawn.Contains(p.Class)))
			{
				if (SlotOf(older, part.Class, section.Setting("hash")) is { } slot)
					component.Textures.Add(new TextureSection(section, part.Class, slot));
			}
		}
	}

	private static HashSet<string> DrawnClasses(ModContext mod, ComponentSections component)
	{
		var drawn = component.Ib.Where(mod.Ini.Sections.Contains).Where(part => SetsIndexBuffer(mod, part));

		return drawn.Select(part => PartLookup.Find(component.SourceOf(part), part)?.Class).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
	}

	private static bool SetsIndexBuffer(ModContext mod, IniSection section) =>
		PartDrawSite.Reach(mod, section).Where("ib").Any(e => !IniNodes.IsNull(e.Entry.ValueCode));

	private static List<ComponentSnapshot> Older(ComponentMatch match) =>
		match.Character.Versions
			.Where(version => version.Index != match.At.Index)
			.Select(version => FixerIndex.Component(version, match.Component))
			.OfType<ComponentSnapshot>()
			.ToList();

	private static string? SlotOf(List<ComponentSnapshot> older, string partClass, string? hash)
	{
		var slots = older
			.SelectMany(c => c.Parts.Where(p => p.Class.Equals(partClass, StringComparison.OrdinalIgnoreCase)))
			.SelectMany(p => p.Textures.Where(t => t.Hash.Equals(hash, StringComparison.OrdinalIgnoreCase)))
			.Select(t => t.Slot)
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();

		return slots is [var only] ? only : null;
	}
}
