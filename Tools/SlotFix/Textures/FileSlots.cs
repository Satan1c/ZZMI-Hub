using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Textures.Slots;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix.Textures;

internal static class FileSlots
{
	private const string LightMap = "LightMap";
	private const string MaterialMap = "MaterialMap";
	private const string Diffuse = "Diffuse";

	public static void Apply(SlotRun run, TextureBlock block)
	{
		SettleNormalMap(run, block);
		SettlePair(run, block);
		ReportDiffuse(run, TextureBlock.Of(block.Section)!);
	}

	private static void SettleNormalMap(SlotRun run, TextureBlock block)
	{
		var misplaced = block.Main.Where(l => l.Slot != SlotTexture.NormalMap && Looks(run, l) == TextureSlot.NormalMap).ToList();
		if (misplaced.Count == 0)
			return;

		var held = block.At(SlotTexture.NormalMap);
		if (misplaced.Count > 1 || (held is not null && Looks(run, held) == TextureSlot.NormalMap))
		{
			foreach (var line in misplaced)
				Disagree(run, block, line, SlotTexture.NormalMap);

			return;
		}

		Move(run, block, misplaced[0], SlotTexture.NormalMap);
		if (held is not null)
			Move(run, block, held, misplaced[0].Slot);
	}

	private static void SettlePair(SlotRun run, TextureBlock block)
	{
		var fresh = TextureBlock.Of(block.Section)!;
		if (Pair(fresh) is not var (light, material))
			return;

		if (!run.MayRead(light.Resource) || !run.MayRead(material.Resource))
			return;

		if (run.Samples.OfForSlots(light.Resource) is not { } first || run.Samples.OfForSlots(material.Resource) is not { } second)
			return;

		if (Rules.OrderPair(first, second) != PairOrder.SecondIsLightMap)
			return;

		Move(run, fresh, light, MaterialMap);
		Move(run, fresh, material, LightMap);
	}

	public static (BlockLine Light, BlockLine Material)? Pair(TextureBlock block)
	{
		var lights = block.Lines.Where(l => l.Slot == LightMap).ToList();
		var materials = block.Lines.Where(l => l.Slot == MaterialMap).ToList();

		return lights.Count == 1 && materials.Count == 1 ? (lights[0], materials[0]) : null;
	}

	private static void ReportDiffuse(SlotRun run, TextureBlock block)
	{
		foreach (var line in block.Main.Where(l => l.Slot != Diffuse && Looks(run, l) == TextureSlot.Diffuse))
			Disagree(run, block, line, Diffuse);
	}

	private static TextureSlot Looks(SlotRun run, BlockLine line) =>
		run.MayRead(line.Resource) ? run.Samples.Hint(line.Resource).Slot : TextureSlot.Unknown;

	public static void Move(SlotRun run, TextureBlock block, BlockLine line, string slot)
	{
		line.Entry.Key = TextureLines.SlotKey(slot);
		run.Edited(block.Section, MessageCode.TextureSlotByFile, line.Resource, line.Slot, slot);
	}

	private static void Disagree(SlotRun run, TextureBlock block, BlockLine line, string looksLike) =>
		run.Warning(block.Section, MessageCode.TextureSlotDisagrees, line.Resource, line.Slot, looksLike);
}
