using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Data.Glow.Checks;

namespace ZZMI_Hub.Data.Glow.Layouts;

public static class Parser
{
	public const string SectionName = "CommandList.SlotFix.CharactersWeapons.Glow";

	public static bool HasGlowSection(IniDocument ini) => ini.Find(SectionName) is not null;

	public static GlowLayouts Parse(IniDocument ini, AssetComponents assets)
	{
		var collected = new CollectedLayouts();

		if (ini.Find(SectionName) is { } section)
			Visit(section.Body, new Dictionary<int, string>(), assets, collected);

		return collected.Done();
	}

	private static void Visit(List<IniNode> body, IReadOnlyDictionary<int, string> inherited, AssetComponents assets, CollectedLayouts collected)
	{
		for (var i = 0; i < body.Count; i++)
		{
			if (body[i] is not IniConditional block)
				continue;

			for (var branch = 0; branch < block.Branches.Count; branch++)
			{
				var name = NameAbove(body, i, block, branch);
				var inner = block.Branches[branch].Body;
				var slots = BranchSlots.Of(inner, inherited);

				Collect(name, slots, assets, collected);
				Visit(inner, slots, assets, collected);
			}
		}
	}

	internal static IniComment? NameAbove(List<IniNode> body, int blockIndex, IniConditional block, int branch)
	{
		var above = branch == 0 ? body.Take(blockIndex) : block.Branches[branch - 1].Body;

		return above.LastOrDefault() as IniComment;
	}

	private static void Collect(IniComment? name, Dictionary<int, string> slots, AssetComponents assets, CollectedLayouts collected)
	{
		if (name is null || slots.Count == 0)
			return;

		if (NameLine.Resolve(name.Text, assets) is not { } targets)
			collected.Unresolved.Add(new UnresolvedGlowName(name.Text.Trim(), name.Line));
		else
			targets.ForEach(target => collected.Add(target, slots, name.Line));
	}
}
