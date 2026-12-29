using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Textures.Slots;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Identification.Textures;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Branches;
using ZZMI_Hub.Tools.SlotFix.Glow;
using ZZMI_Hub.Tools.SlotFix.Lines;
using ZZMI_Hub.Tools.SlotFix.NormalMaps;
using ZZMI_Hub.Tools.SlotFix.Swaps;
using ZZMI_Hub.Tools.SlotFix.Textures;

namespace ZZMI_Hub.Tools.SlotFix.Overrides;

internal sealed class TextureOverrides(SlotRun run, ComponentSections component)
{
	public static void Check(SlotRun run, ComponentSections component) =>
		new TextureOverrides(run, component).Run(check: true);

	public static void Convert(SlotRun run, ComponentSections component) =>
		new TextureOverrides(run, component).Run(check: false);

	private void Run(bool check)
	{
		var present = component.Ib.Where(run.Ini.Sections.Contains).ToList();

		if (present.Any(run.Checked.Takes))
		{
			foreach (var texture in component.Textures)
				run.Textures.Expect(component, texture.Section);
		}

		if (check)
			ReportLeft();

		var parts = present.Where(s => !IniNodes.IsNull(IniNodes.TopLevel(s, "ib")) && !SkipOnlyParts.Is(s));
		foreach (var part in parts.ToList())
		{
			ConvertPart(part, run.Checked.Takes(part) ? PartLookup.Find(component.SourceOf(part), part) : null, check);

			if (!check)
				ReportConditional(part);
		}
	}

	private void ConvertPart(IniSection part, PartSnapshot? fixer, bool check)
	{
		var hidden = HidesNormalMap(part);
		var found = HashTextures(fixer, hidden).Concat(RegisterTextures(part, report: !check)).ToList();
		var textures = WithFlatNormalMap(PairSlots.Order(run, found), fixer);

		var swaps = Swaps(fixer, hidden);
		if (textures.Count == 0 && swaps.Count == 0)
			return;

		var bare = StaysBare(part, fixer, textures);
		var placed = bare ? textures.Where(t => t.Slot != SlotTexture.NormalMap).ToList() : textures;
		var placedSwaps = bare ? swaps.Where(s => s.Slot != SlotTexture.NormalMap).ToList() : swaps;

		var wanted = Chosen(placed);
		if (Clash(part, placed, wanted, placedSwaps) is { } slot)
		{
			if (check)
				Fail(part, fixer, textures, swaps, slot);

			return;
		}

		if (check || run.Textures.AnyFailed(textures) || run.Textures.AnyFailed(swaps))
			return;

		run.Textures.Done(component, textures);
		run.Textures.DoneSwaps(component, swaps);
		Settle(found, swaps);

		if (wanted.Count > 0 || placedSwaps.Count > 0)
			Place(part, fixer, wanted, placedSwaps);
	}

	private void Place(IniSection part, PartSnapshot? fixer, List<SlotTexture> wanted, List<SlotSwap> swaps)
	{
		Report(part, Apply(part, wanted, swaps));
		ReportRegister7(part, wanted);

		if (IsLinkedByName(fixer))
			run.Info(ReportSubject.Of(part), MessageCode.TexturesLinkedByName, part.Name);
	}

	private bool StaysBare(IniSection part, PartSnapshot? fixer, List<SlotTexture> textures) =>
		BareParts.LacksNormalMap(fixer) && !TextureLines.IsSet(run.Mod, part, SlotTexture.NormalMap)
		&& !textures.Any(t => t is { Slot: SlotTexture.NormalMap, Register: not null });

	private bool HidesNormalMap(IniSection part) =>
		TextureLines.CurrentTarget(run.Mod, part, SlotTexture.NormalMap) is { } current
			? current.Equals(TextureLines.FlatNormalMap, StringComparison.OrdinalIgnoreCase)
			: run.Checked.HidesNormalMap(part);

	private void Settle(List<SlotTexture> found, List<SlotSwap> swaps)
	{
		var shared = PairSlots.Shared(found) ?? [];
		var decided = found.Where(t =>
		{
			var atRegister7 = t.Register is { } line && Register7.IsAt(line);

			return !atRegister7 && !shared.Contains(t.Resource, StringComparer.OrdinalIgnoreCase);
		});

		run.Settled.UnionWith(decided.Select(t => t.Resource).Concat(swaps.SelectMany(s => s.Resources)));
	}

	private void ReportRegister7(IniSection part, List<SlotTexture> wanted)
	{
		foreach (var texture in wanted.Where(t => t.Register is { } line && Register7.IsAt(line)))
			run.Info(ReportSubject.Of(part, texture.Register!), MessageCode.Register7TakenAsMaterialMap, texture.Resource);
	}

	private bool IsLinkedByName(PartSnapshot? fixer) => fixer is not null && component.LinkedByName.Contains(fixer.Class);

	private List<SlotTexture> WithFlatNormalMap(List<SlotTexture> textures, PartSnapshot? fixer)
	{
		if (!IsLinkedByName(fixer) || textures.Any(t => t.Slot == SlotTexture.NormalMap))
			return textures;

		return [.. textures, new SlotTexture(SlotTexture.NormalMap, TextureLines.FlatNormalMap, null, null)];
	}

	private string? Clash(IniSection part, List<SlotTexture> textures, List<SlotTexture> wanted, List<SlotSwap> swaps) =>
		Conflict(textures) ?? Contradiction(part, wanted) ?? SwapClash(part, wanted, swaps) ?? OwnClash(part, wanted, swaps);

	private Applied Apply(IniSection part, List<SlotTexture> wanted, List<SlotSwap> swaps)
	{
		var family = TextureFamily.Of(part);

		var own = Own(part, wanted, swaps);

		var places = own.Above(BranchPlacements.Of(run, part, family)).Select(at => (At: at, Added: Missing(part, wanted, at))).ToList();
		var added = wanted.Where(t => places.Exists(p => p.Added.Contains(t))).ToList();

		var converted = own.Convert(places[0].At, family);
		var moved = wanted.Where(t => t.Register is null || !converted.Contains(t.Register)).ToList();

		foreach (var place in places)
			TextureLines.Place(run, place.At, TextureLines.NewLines([.. place.Added.Intersect(moved)], swaps, family, run.Files), family);

		var removed = TextureLines.RemoveOld(part, moved);

		var toggles = converted.Except(wanted.Select(t => t.Register)).Count();

		return new Applied(added, swaps, toggles, family, places.Exists(p => p.At.AddsRun), removed);
	}

	private List<SlotTexture> Missing(IniSection part, List<SlotTexture> wanted, Placement at) =>
		[.. wanted.Where(t => !TextureLines.IsSet(run.Mod, part, t.Slot, at.Scope))];

	private void Report(IniSection part, Applied applied)
	{
		var count = applied.Added.Count + applied.Swaps.Count + applied.Toggles;
		if (count == 0)
		{
			ReportOtherEdits(part, applied);
			return;
		}

		run.Edited(part, MessageCode.TexturesConverted, part.Name, count);

		if (applied.Added.Any(TextureLines.IsFlattened) || applied.Swaps.Any(IsFlattenedSwap))
			run.Edited(part, MessageCode.NormalMapFlattened, part.Name);
	}

	private bool IsFlattenedSwap(SlotSwap swap) =>
		swap.Slot == SlotTexture.NormalMap && (swap.Hidden || swap.Resources.Any(r => !run.Files.Has(r)));

	private void ReportOtherEdits(IniSection part, Applied applied)
	{
		if (applied.AddedRun)
			run.Edited(part, MessageCode.Added, $"`run = {applied.Family.Run}`");

		foreach (var register in applied.RemovedRegisters)
			run.Edited(part, MessageCode.Dropped, $"`{register.Key}`");
	}

	private static List<SlotTexture> Chosen(List<SlotTexture> textures) =>
		textures.GroupBy(t => t.Slot)
			.Select(g => g.LastOrDefault(t => t.Register is not null) ?? g.First())
			.OrderBy(t => Array.IndexOf(SlotTexture.Slots, t.Slot))
			.ToList();

	private IEnumerable<SlotTexture> HashTextures(PartSnapshot? fixer, bool hidden) =>
		fixer is null ? [] : component.Textures
			.Where(t => Belongs(t, fixer) && SlotTexture.SlotOf(t.Slot) is not null
				&& SlotTexture.IsUsable(t.Section.Value("this")) && run.Swaps.Of(t.Section) is null)
			.Select(t => SlotTexture.Swapped(
				run.Files, SlotTexture.SlotOf(t.Slot)!, ModAnalysis.ResourceName(t.Section.Value("this")!), t.Section, hidden));

	private List<SlotSwap> Swaps(PartSnapshot? fixer, bool hidden) =>
		fixer is null ? [] : component.Textures
			.Where(t => Belongs(t, fixer) && SlotTexture.SlotOf(t.Slot) is not null && run.Swaps.Of(t.Section) is not null)
			.DistinctBy(t => (t.Section, t.Slot))
			.Select(t => new SlotSwap(SlotTexture.SlotOf(t.Slot)!, t.Section, run.Swaps.Of(t.Section)!, hidden))
			.ToList();

	private void ReportLeft()
	{
		var left = component.Textures.Select(t => t.Section).Where(s => run.Swaps.IsLeft(s) && run.Textures.Mention(s));

		foreach (var section in left.ToList())
			run.Info(ReportSubject.Of(section), MessageCode.TextureSwapLeft, section.Name);
	}

	private IEnumerable<SlotTexture> RegisterTextures(IniSection part, bool report)
	{
		foreach (var line in part.Body.OfType<IniEntry>().Where(e => SlotTexture.IsRegister(e.Key)))
		{
			var slot = MainSlots.OfRegister(line.Key) ?? MaterialMapAtRegister7(part, line, report);
			if (slot is null || !SlotTexture.IsUsable(line.Value))
			{
				if (report)
					run.Info(ReportSubject.Of(part, line), MessageCode.TextureRegisterLeft, line.Key);
			}
			else
				yield return new SlotTexture(slot, ModAnalysis.ResourceName(line.ValueCode), null, line);
		}
	}

	private string? MaterialMapAtRegister7(IniSection part, IniEntry line, bool report)
	{
		var resource = ModAnalysis.ResourceName(line.ValueCode);
		if (!Register7.IsAt(line) || !SlotTexture.IsUsable(line.Value) || Register7.Of(run, resource) != Register7Verdict.MaterialMap)
			return null;

		if (HoldsOthers(part))
			return null;

		var current = TextureLines.CurrentTarget(run.Mod, part, MainSlots.MaterialMap);
		if (current is not null && !current.Equals(resource, StringComparison.OrdinalIgnoreCase))
		{
			if (report)
				run.Warning(ReportSubject.Of(part, line), MessageCode.Register7WouldClash, resource);

			return null;
		}

		return MainSlots.MaterialMap;
	}

	private bool HoldsOthers(IniSection part) =>
		RunStep.Of(run.Mod, part.Body).Select(s => s.Node).OfType<IniEntry>()
			.Any(e => Register7.IsAt(e) && SlotTexture.IsUsable(e.Value) && Register7.Of(run, ModAnalysis.ResourceName(e.ValueCode)) != Register7Verdict.MaterialMap);

	private void ReportConditional(IniSection part)
	{
		foreach (var line in part.Walk().Where(e => e.Container != part.Body && SlotTexture.IsRegister(e.Entry.Key)))
			run.Info(ReportSubject.Of(part, line.Entry), MessageCode.TextureRegisterConditional, line.Entry.Key);
	}

	internal static bool Belongs(TextureSection texture, PartSnapshot part) =>
		texture.PartClass.Equals(part.Class, StringComparison.OrdinalIgnoreCase)
		|| part.Textures.Any(t => t.Slot.Equals(texture.Slot, StringComparison.OrdinalIgnoreCase)
			&& t.Hash.Equals(texture.Section.Setting("hash"), StringComparison.OrdinalIgnoreCase));

	private static string? Conflict(List<SlotTexture> textures) =>
		textures.GroupBy(t => t.Slot)
			.FirstOrDefault(g => g.Select(t => t.Resource).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)?.Key;

	private string? Contradiction(IniSection part, List<SlotTexture> wanted) =>
		wanted.FirstOrDefault(t => TextureLines.CurrentTarget(run.Mod, part, t.Slot) is { } current
			&& !current.Equals(TextureLines.Target(t), StringComparison.OrdinalIgnoreCase))?.Slot;

	private string? SwapClash(IniSection part, List<SlotTexture> wanted, List<SlotSwap> swaps) =>
		swaps.GroupBy(s => s.Slot)
			.FirstOrDefault(g => g.Count() > 1 || wanted.Any(t => t.Slot == g.Key) || TextureLines.IsSet(run.Mod, part, g.Key))?.Key;

	private string? OwnClash(IniSection part, List<SlotTexture> wanted, List<SlotSwap> swaps) =>
		Own(part, wanted, swaps).Clash(BranchPlacements.Of(run, part, TextureFamily.Of(part)));

	private OwnTextures Own(IniSection part, List<SlotTexture> wanted, List<SlotSwap> swaps)
	{
		var textures = wanted.Where(t => t.Override is not null || t.Register is not null && !TextureLines.IsSet(run.Mod, part, t.Slot))
			.Select(t => new ReplacedSlot(t.Slot, [t.Resource], t.Register));

		return new OwnTextures(run.Mod, part, [.. textures, .. swaps.Select(s => new ReplacedSlot(s.Slot, s.Resources))]);
	}

	private void Fail(IniSection part, PartSnapshot? fixer, List<SlotTexture> textures, List<SlotSwap> swaps, string slot)
	{
		run.Warning(part, MessageCode.TextureConflict, part.Name, slot);

		var overrides = fixer is null ? [] : component.Textures.Where(t => Belongs(t, fixer)).Select(t => t.Section);
		run.Textures.Fail(overrides, textures.Select(t => t.Resource).Concat(swaps.SelectMany(s => s.Resources)));
	}

	private sealed record Applied(List<SlotTexture> Added, List<SlotSwap> Swaps, int Toggles, TextureFamily Family, bool AddedRun, List<IniEntry> RemovedRegisters);
}
