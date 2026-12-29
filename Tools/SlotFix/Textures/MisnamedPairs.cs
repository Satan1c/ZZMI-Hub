using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini.Renames;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix.Textures;

internal static class MisnamedPairs
{
	private const string LightMap = "LightMap";
	private const string MaterialMap = "MaterialMap";

	public static void Run(SlotRun run)
	{
		var related = ModCommandLists.Mods(run.Mod);
		var pairs = related.SelectMany(NamedPair.In).ToList();
		var inverted = new InvertedPairs();

		var schemes = AuthorSchemes(related, pairs, inverted);
		var certain = pairs
			.Where(p => p.Mod == run.Mod && schemes.Contains(p.Scheme) && inverted.Contains(p) && (run.ChecksFiles || !NeedsSlotSwap(run, p)))
			.ToList();
		if (certain.Count == 0)
			return;

		if (run.ChecksFiles)
			certain.ForEach(pair => PutSlotsInOrder(run, pair));

		var swaps = certain.SelectMany(p => new[] { (p.Light, p.Material.Name), (p.Material, p.Light.Name) }).ToList();
		SectionRenames.Apply(run.Mod, run.Step, swaps, related, MessageCode.MisnamedPairRenamed);
	}

	private static HashSet<string> AuthorSchemes(List<ModContext> related, List<NamedPair> pairs, InvertedPairs inverted)
	{
		var crossings = related.SelectMany(Crossings).ToList();

		return pairs
			.Where(p => crossings.Any(c => c.Materials.Contains(p.Light.Name) && c.Lights.Contains(p.Material.Name)) && inverted.Contains(p))
			.Select(p => p.Scheme)
			.ToHashSet();
	}

	private static IEnumerable<(HashSet<string> Materials, HashSet<string> Lights)> Crossings(ModContext mod) =>
		mod.Ini.Walk().GroupBy(e => e.Section).Select(section => (Targets(section, MaterialMap), Targets(section, LightMap)));

	private static HashSet<string> Targets(IEnumerable<ScopedEntry> section, string slot) =>
		section.Where(e => SlotOf(e.Entry) == slot)
			.Select(e => ModAnalysis.ResourceName(e.Entry.ValueCode))
			.ToHashSet(StringComparer.OrdinalIgnoreCase);

	private static string? SlotOf(IniEntry entry) => TextureFamily.All.Select(f => f.SlotOf(entry.Key)).FirstOrDefault(slot => slot is not null);

	private static void PutSlotsInOrder(SlotRun run, NamedPair pair)
	{
		foreach (var (block, light, material) in PartsNamedFor(run, pair).ToList())
		{
			FileSlots.Move(run, block, light, MaterialMap);
			FileSlots.Move(run, block, material, LightMap);
		}
	}

	private static bool NeedsSlotSwap(SlotRun run, NamedPair pair) => PartsNamedFor(run, pair).Any();

	private static IEnumerable<(TextureBlock Block, BlockLine Light, BlockLine Material)> PartsNamedFor(SlotRun run, NamedPair pair)
	{
		foreach (var section in TextureBlock.Sections(run.Ini))
		{
			var block = TextureBlock.Of(section)!;
			if (FileSlots.Pair(block) is { } lines && IsNamedFor(pair, lines.Light, lines.Material))
				yield return (block, lines.Light, lines.Material);
		}
	}

	private static bool IsNamedFor(NamedPair pair, BlockLine light, BlockLine material) =>
		light.Resource.Equals(pair.Light.Name, StringComparison.OrdinalIgnoreCase)
		&& material.Resource.Equals(pair.Material.Name, StringComparison.OrdinalIgnoreCase);
}
