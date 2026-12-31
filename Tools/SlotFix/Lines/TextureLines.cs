using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Identification.Textures;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Skin;
using ZZMI_Hub.Tools.SlotFix.Swaps;
using ZZMI_Hub.Tools.SlotFix.Textures;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal static class TextureLines
{
	public const string SetTextures = @"CommandList\ZZMI\SetTextures";
	public const string SkinTexture = ZzmiSlotFix.SkinTexture;
	public const string FlatNormalMap = @"Resource\ZZMI\FlatNormalMap";

	public static string SlotKey(string slot) => TextureFamily.Zzmi.SlotKey(slot);

	public static string Target(SlotTexture texture) => IsFlattened(texture) ? FlatNormalMap : texture.Resource;

	public static bool IsFlattened(SlotTexture texture) => texture is { Slot: SlotTexture.NormalMap, Override: not null, Shipped: false };

	public static List<IniNode> NewLines(List<SlotTexture> added, List<SlotSwap> swaps, TextureFamily family, TextureFiles files)
	{
		var lines = new List<IniNode>();
		foreach (var slot in SlotTexture.Slots)
		{
			foreach (var texture in added.Where(t => t.Slot == slot))
				lines.AddRange(Lines(texture, family));

			foreach (var swap in swaps.Where(s => s.Slot == slot))
			{
				if (swap is { Slot: SlotTexture.NormalMap, Hidden: true })
					lines.Add(FlatLine(family));

				lines.AddRange(SwapLines(swap, swap.Tree, family, files));
			}
		}

		return lines;
	}

	internal static IniEntry FlatLine(TextureFamily family) => new(family.SlotKey(SlotTexture.NormalMap), "ref " + FlatNormalMap);

	internal static List<IniNode> Lines(SlotTexture texture, TextureFamily family)
	{
		var lines = new List<IniNode> { new IniEntry(family.SlotKey(texture.Slot), "ref " + Target(texture)) };

		if (IsFlattened(texture))
			lines.Add(new IniComment($" {family.SlotKey(texture.Slot)} = ref {texture.Resource}"));

		return lines;
	}

	internal static List<IniNode> SwapLines(SlotSwap swap, List<IniNode> tree, TextureFamily family, TextureFiles files)
	{
		var lines = new List<IniNode>();
		foreach (var node in tree)
		{
			if (node is IniEntry line)
				lines.AddRange(Lines(SlotTexture.Swapped(files, swap.Slot, ModAnalysis.ResourceName(line.ValueCode), swap.Own ? null : swap.Section, swap.Hidden), family));
			else if (node is IniConditional block)
				lines.Add(SwapBlock(swap, block, family, files));
		}

		return lines;
	}

	private static IniConditional SwapBlock(SlotSwap swap, IniConditional block, TextureFamily family, TextureFiles files)
	{
		var copy = new IniConditional();
		foreach (var branch in block.Branches)
		{
			var added = new IniBranch(branch.Kind, branch.Condition);
			added.Body.AddRange(SwapLines(swap, branch.Body, family, files));
			copy.Branches.Add(added);
		}

		return copy;
	}

	public static void Place(SlotRun run, Placement at, List<IniNode> lines, TextureFamily family)
	{
		if (at.AddsRun)
			lines.Add(new IniEntry("run", family.Run));

		if (at.Before is null)
			IniNodes.AddToEnd(at.Container, lines);
		else
			at.Container.InsertRange(at.Container.IndexOf(at.Before), lines);

		ReportInPeer(run, at.Home, lines.Count);
	}

	public static Placement PlacementOf(SlotRun run, IniSection part, TextureFamily family)
	{
		var site = PartDrawSite.Of(run.Mod, part);
		var home = HomeOf(part, site, family);
		var set = RunLine(home, family.Run);

		var anchor = set ?? RunLine(home, SkinTexture) ?? (home == part ? (site ?? BindingSite(run, part))?.Via : null);

		return new Placement(home, anchor?.Container ?? home.Body, anchor?.Entry ?? FirstDraw(home), AddsRun: set is null)
		{
			Scope = [.. home == part ? [] : site!.Via.Scope, .. anchor?.Scope ?? []],
		};
	}

	internal static IEnumerable<ScopedEntry> ScopedWalk(ModContext mod, IniSection part)
	{
		var outer = PartDrawSite.Of(mod, part)?.Via.Scope ?? [];

		return PartDrawSite.Walk(mod, part).Select(e => e.Section == part ? e : e with { Scope = [.. outer, .. e.Scope] });
	}

	private static PartDrawSite? BindingSite(SlotRun run, IniSection part) =>
		part.Body.OfType<IniEntry>().Any(e => e.Is("drawindexed")) ? null : PartDrawSite.OfBinding(run.Mod, part);

	private static void ReportInPeer(SlotRun run, IniSection home, int count)
	{
		if (run.Mod.OwnerOf(home) != run.Mod)
			run.Edited(home, MessageCode.Added, Plural.Count(count, "texture line", "texture lines"));
	}

	private static IniSection HomeOf(IniSection part, PartDrawSite? site, TextureFamily family) =>
		site is { Shared: false } && RunLine(part, family.Run) is null && RunLine(part, SkinTexture) is null ? site.Body : part;

	public static List<IniEntry> RemoveOld(IniSection part, List<SlotTexture> wanted)
	{
		var registers = part.Body.OfType<IniEntry>().Where(e => wanted.Any(t => t.Register is { } line && Repeats(e, line))).ToList();
		part.Body.RemoveAll(n => n is IniEntry e && registers.Contains(e));

		return registers;
	}

	public static bool Repeats(IniEntry entry, IniEntry line) =>
		entry.Is(line.Key) && ModAnalysis.ResourceName(entry.ValueCode).Equals(ModAnalysis.ResourceName(line.ValueCode), StringComparison.OrdinalIgnoreCase);

	public static bool IsSet(ModContext mod, IniSection part, string slot) => LineOf(mod, part, slot) is not null;

	public static bool IsSet(ModContext mod, IniSection part, string slot, IReadOnlyList<BranchScope> scope) =>
		ScopedWalk(mod, part).Any(e => IsSlotLine(e.Entry, slot) && BranchScopes.AreNested(e.Scope, scope));

	public static string? CurrentTarget(ModContext mod, IniSection part, string slot) =>
		LineOf(mod, part, slot) is { } line ? ModAnalysis.ResourceName(line.ValueCode) : null;

	public static bool SetsOther(IniEntry line, ReplacedSlot replaced) =>
		SlotTexture.IsUsable(line.Value) && Binds(line, replaced.Slot)
		&& !replaced.Resources.Append(FlatNormalMap).Contains(ModAnalysis.ResourceName(line.ValueCode), StringComparer.OrdinalIgnoreCase);

	public static bool Binds(IniEntry line, string slot) => MainSlots.OfRegister(line.Key) == slot || IsSlotLine(line, slot);

	public static bool SetsRegisters(IniSection part) => part.Walk().Any(e => SlotTexture.IsRegister(e.Entry.Key));

	public static IniEntry? SetTexturesRun(IniSection part) =>
		TextureFamily.All.Select(f => part.Body.OfType<IniEntry>().FirstOrDefault(f.IsRun)).FirstOrDefault(e => e is not null);

	public static List<ReplacedSkin> SkinRuns(ModContext mod, IniSection part, TextureFamily family)
	{
		var direct = ScopedWalk(mod, part)
			.Where(e => IsSkinRun(e.Entry) && e.Container.OfType<IniEntry>().Any(family.IsRun))
			.Select(e => new ReplacedSkin(e, e.Container, e.Scope));

		var nested = part.Walk().Where("run")
			.Where(call => call.Container.OfType<IniEntry>().Any(family.IsRun))
			.SelectMany(call => ListedSkins(mod, part, call));

		return [.. direct.Concat(nested).DistinctBy(s => s.Run.Entry)];
	}

	private static IEnumerable<ReplacedSkin> ListedSkins(ModContext mod, IniSection part, ScopedEntry call)
	{
		var lists = PartDrawSite.Reached(mod, call.Entry, [part]);
		if (PartDrawSite.SharedWithOtherParts(mod, part, lists))
			return [];

		return lists.SelectMany(l => l.Walk()).Where(e => IsSkinRun(e.Entry)).Select(e => new ReplacedSkin(e, call.Container, call.Scope));
	}

	public static bool IsSkinRun(IniEntry entry) => IsRunOf(entry, SkinTexture);

	private static IniEntry? LineOf(ModContext mod, IniSection part, string slot) =>
		PartDrawSite.Walk(mod, part).Select(e => e.Entry).FirstOrDefault(e => IsSlotLine(e, slot));

	public static bool IsSlotLine(IniEntry entry, string slot) => TextureFamily.All.Any(f => entry.Is(f.SlotKey(slot)));

	private static ScopedEntry? RunLine(IniSection part, string target) => part.Walk().FirstOrDefault(e => IsRunOf(e.Entry, target));

	private static bool IsRunOf(IniEntry entry, string target) =>
		entry.Is("run") && entry.ValueCode.Trim().Equals(target, StringComparison.OrdinalIgnoreCase);

	private static IniNode? FirstDraw(IniSection part) => part.Body.Find(DrawsHere) is { } draw ? WithComment(part.Body, draw) : null;

	internal static IniNode WithComment(List<IniNode> body, IniNode node)
	{
		var at = body.IndexOf(node);

		return at > 0 && body[at - 1] is IniComment comment ? comment : node;
	}

	private static bool DrawsHere(IniNode node) => node switch
	{
		IniEntry entry => entry.Is("drawindexed"),
		IniConditional block => block.Branches.Any(b => b.Body.Any(DrawsHere)),
		_ => false,
	};
}
