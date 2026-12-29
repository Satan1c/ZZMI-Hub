using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.SlotFix.Lines;
using ZZMI_Hub.Tools.SlotFix.Overrides;

namespace ZZMI_Hub.Tools.SlotFix.Glow;

internal static class GlowTextures
{
	private const string GlowMap = "GlowMap";

	public static void Apply(SlotRun run, TextureBlock block)
	{
		var glow = block.Lines.Where(l => ZzmiSlots.IsGlow(l.Slot)).ToList();
		if (glow.Count == 0)
			return;

		var black = glow.Where(l => run.Blacks.Is(l.Resource)).ToList();
		var released = black.Count == glow.Count ? Collapse(run, block, glow) : Empty(run, block, black);

		UnusedResources.Drop(run, released);
	}

	private static IEnumerable<string> Collapse(SlotRun run, TextureBlock block, List<BlockLine> glow)
	{
		if (glow is [{ Slot: GlowMap, Resource: ZzmiSlots.EmptyGlowMap }])
			return [];

		SetEmpty(glow[0], GlowMap);
		foreach (var line in glow.Skip(1))
			block.Section.Body.Remove(line.Entry);

		run.Edited(block.Section, MessageCode.GlowEmptied, glow.Count);

		return glow.Select(l => l.Resource);
	}

	private static IEnumerable<string> Empty(SlotRun run, TextureBlock block, List<BlockLine> black)
	{
		var changed = black.Where(l => !l.Resource.Equals(ZzmiSlots.EmptyGlowMap, StringComparison.OrdinalIgnoreCase)).ToList();
		if (changed.Count == 0)
			return [];

		foreach (var line in changed)
			SetEmpty(line, line.Slot);

		run.Edited(block.Section, MessageCode.GlowEmptied, changed.Count);

		return changed.Select(l => l.Resource);
	}

	private static void SetEmpty(BlockLine line, string slot)
	{
		line.Entry.Key = TextureLines.SlotKey(slot);
		line.Entry.Value = "ref " + ZzmiSlots.EmptyGlowMap;
	}
}
