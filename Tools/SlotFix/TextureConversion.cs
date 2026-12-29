using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Branches;
using ZZMI_Hub.Tools.SlotFix.NormalMaps;
using ZZMI_Hub.Tools.SlotFix.Overrides;
using ZZMI_Hub.Tools.SlotFix.Skin;

namespace ZZMI_Hub.Tools.SlotFix;

internal static class TextureConversion
{
	public static void Run(SlotRun run, ModFingerprint fingerprint, List<ComponentSections> components)
	{
		run.Checked.Read(run, components);

		foreach (var component in components)
			TextureOverrides.Check(run, component);

		foreach (var component in components)
			TextureOverrides.Convert(run, component);

		foreach (var component in components)
			BranchedTextures.Convert(run, component);

		FinishedTextures.Remove(run, components);
		SkinTextures.Run(run, fingerprint, components);
		MissingMaps.Run(run, components);
		LeftoverMaps.Remove(run, components);
	}

	public static List<ComponentSections> Components(SlotRun run, ModFingerprint fingerprint)
	{
		var components = fingerprint.Components.Select(match => ComponentSections.Find(fingerprint, match, run.Mod, run.ChecksFiles)).ToList();

		foreach (var component in components)
		{
			component.Filtered.AddRange(component.Ib.Where(part => PartDrawSite.Walk(run.Mod, part).Any(line => TextureFilters.IsLine(line.Entry))));
			component.Ib.RemoveAll(component.Filtered.Contains);

			StaleTextures.Add(run.Mod, fingerprint, component);
		}

		return components;
	}
}
