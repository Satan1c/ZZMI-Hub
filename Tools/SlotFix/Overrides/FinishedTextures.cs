using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Branches;
using ZZMI_Hub.Tools.SlotFix.Lines;
using ZZMI_Hub.Tools.SlotFix.Skin;

namespace ZZMI_Hub.Tools.SlotFix.Overrides;

internal static class FinishedTextures
{
	private static readonly string[] SwapKeys = ["hash", "this", "match_priority"];

	public static void Remove(SlotRun run, List<ComponentSections> components)
	{
		DropSkinRuns(run);

		var finished = run.Textures.Finished().ToLookup(section => IsStillNeeded(run, components, section));

		foreach (var section in finished[true])
			run.Textures.Keep(section, Resources(run, section));

		var dropped = finished[false].Concat(Variants(run)).Distinct().ToList();

		foreach (var section in dropped)
			Drop(run, section);
	}

	private static void DropSkinRuns(SlotRun run)
	{
		var swaps = run.Ini.OfKind(IniSectionKind.TextureOverride).Where(s => SwapsConverted(run, s));

		foreach (var section in run.Textures.Finished().Union(swaps).ToList())
		{
			foreach (var skin in section.Walk().Where(e => TextureLines.IsSkinRun(e.Entry)).ToList())
			{
				skin.RemoveWithEmptyBlocks();
				run.Edited(section, MessageCode.Dropped, $"`{skin.Entry}`");
			}
		}
	}

	private static bool IsStillNeeded(SlotRun run, List<ComponentSections> components, IniSection section) =>
		components.Any(c => c.Textures.Any(t => t.Section == section) && (SkinReliance.Any(run, c) || SkinReliance.AnyFiltered(run, c, section)));

	private static IEnumerable<string> Resources(SlotRun run, IniSection section) =>
		(ListedTexture.ListOf(run, section) ?? section).Walk().Where("this").Select(e => ModAnalysis.ResourceName(e.Entry.ValueCode));

	private static void Drop(SlotRun run, IniSection section)
	{
		var list = ListedTexture.ListOf(run, section);

		if (OnlySwaps(section) || run.Swaps.Of(section) is not null || list is not null)
		{
			run.Remove(section);
			run.Edited(section, MessageCode.Dropped, $"[{section.Name}]");

			if (list is not null)
				DropUnused(run, list);
		}
		else if (section.Body.OfType<IniEntry>().FirstOrDefault(e => e.Is("this")) is { } swap)
		{
			section.Body.Remove(swap);
			run.Edited(section, MessageCode.Dropped, $"`this` of [{section.Name}]");
		}
	}

	internal static void DropUnused(SlotRun run, IniSection list)
	{
		if (ModCommandLists.Mods(run.Mod).SelectMany(m => m.Ini.Sections).Any(s => s != list && PartDrawSite.Runs(s, list)))
			return;

		run.Remove(list);
		run.Edited(list, MessageCode.Dropped, $"[{list.Name}]");
	}

	private static IEnumerable<IniSection> Variants(SlotRun run) =>
		run.Ini.OfKind(IniSectionKind.TextureOverride).Where(s => !run.Known.Contains(s) && IsVariant(run, s)).ToList();

	private static bool IsVariant(SlotRun run, IniSection section) =>
		OnlySwaps(section) && SwapsConverted(run, section);

	private static bool SwapsConverted(SlotRun run, IniSection section) =>
		section.Value("this") is { } resource && SlotTexture.IsUsable(resource)
			&& run.Textures.IsConverted(ModAnalysis.ResourceName(resource));

	internal static bool OnlySwaps(IniSection section) => IniNodes.OnlyHasKeys(section, SwapKeys);
}
