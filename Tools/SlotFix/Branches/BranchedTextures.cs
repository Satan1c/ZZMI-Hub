using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.SlotFix.Lines;
using ZZMI_Hub.Tools.SlotFix.NormalMaps;
using ZZMI_Hub.Tools.SlotFix.Overrides;
using ZZMI_Hub.Tools.SlotFix.Skin;
using ZZMI_Hub.Tools.SlotFix.Swaps;

namespace ZZMI_Hub.Tools.SlotFix.Branches;

internal static class BranchedTextures
{
	public static void Convert(SlotRun run, ComponentSections component)
	{
		var plans = Plans(run, component);

		if (plans.Any(plan => !IsClear(run, plan)) || plans.Count > 0 && ReplacesOwn(run, component))
			return;

		foreach (var plan in plans)
			Apply(run, component, plan);

		foreach (var list in plans.SelectMany(p => p.Registers).Select(r => r.List).Distinct())
			FinishedTextures.DropUnused(run, list);
	}

	private static List<PartPlan> Plans(SlotRun run, ComponentSections component) =>
		component.Ib.Where(run.Ini.Sections.Contains)
			.Select(part => Plan(run, component, part))
			.OfType<PartPlan>()
			.ToList();

	private static bool ReplacesOwn(SlotRun run, ComponentSections component)
	{
		var clash = component.Ib.Where(run.Ini.Sections.Contains)
			.Select(part => (Part: part, Slot: OwnSlot(run, component, part)))
			.FirstOrDefault(c => c.Slot is not null);

		if (clash.Slot is null)
			return false;

		run.Warning(clash.Part, MessageCode.TextureConflict, clash.Part.Name, clash.Slot);

		return true;
	}

	private static string? OwnSlot(SlotRun run, ComponentSections component, IniSection part)
	{
		if (PartLookup.Find(component.SourceOf(part), part) is not { } fixer)
			return null;

		var sites = Sites(run, part);
		var own = Own(run, part, ListedTextures(run, Owned(component, fixer)), Registers(run, part, fixer, sites));
		var places = sites.SelectMany(site => site.Branches.Select(site.PlacementIn)).ToList();

		return places.Count == 0 ? own.FirstSlot : places.Select(own.Clash).FirstOrDefault(slot => slot is not null);
	}

	private static OwnTextures Own(SlotRun run, IniSection part, List<ListedTexture> textures, List<RegisterList> registers)
	{
		var swapped = textures.Where(t => t.Override is not null).Select(t => new ReplacedSlot(t.Slot, t.Resources));
		var bound = registers.Where(r => r.Texture is not null).Select(r => new ReplacedSlot(r.Texture!.Slot, r.Texture.Resources, r.Call));

		return new OwnTextures(run.Mod, part, [.. swapped, .. bound]);
	}

	private static List<RegisterList> Registers(SlotRun run, IniSection part, PartSnapshot fixer, List<SkinSite> sites) =>
		sites.Count > 0 && sites[0].List == part ? RegisterList.Of(run, part, fixer) : [];

	private static List<SkinSite> Sites(SlotRun run, IniSection part) =>
		[.. new[] { SkinSite.Direct(part), SkinSite.Of(run, part) }.OfType<SkinSite>()];

	private static PartPlan? Plan(SlotRun run, ComponentSections component, IniSection part)
	{
		var sites = Sites(run, part);
		if (PartLookup.Find(component.SourceOf(part), part) is not { } fixer || sites.Count == 0)
			return null;

		var owned = Owned(component, fixer);
		var textures = ListedTextures(run, owned);
		var unread = UnreadLists(run, owned);

		var first = sites[0];
		var direct = first.List == part;
		var unslotted = direct ? owned.Where(t => SlotTexture.SlotOf(t.Slot) is null).ToList() : [];
		var registers = Registers(run, part, fixer, sites);
		textures.AddRange(registers.Select(r => r.Texture).OfType<ListedTexture>());

		return textures.Count == 0 && unslotted.Count == 0 && registers.Count == 0
			? null
			: new PartPlan(part, sites, textures, unread, unslotted, registers, BareParts.LacksNormalMap(fixer));
	}

	private static List<TextureSection> Owned(ComponentSections component, PartSnapshot fixer) =>
		[.. component.Textures.Where(t => TextureOverrides.Belongs(t, fixer))];

	private static List<ListedTexture> ListedTextures(SlotRun run, List<TextureSection> owned) =>
		owned
			.Select(t => ListedTexture.Of(run, t))
			.OfType<ListedTexture>()
			.DistinctBy(t => (t.Override, t.Slot))
			.ToList();

	private static List<(IniSection Override, IniSection List)> UnreadLists(SlotRun run, List<TextureSection> owned) =>
		owned
			.Select(t => (Override: t.Section, List: ListedTexture.UnreadList(run, t.Section)))
			.Where(u => u.List is not null)
			.DistinctBy(u => u.Override)
			.Select(u => (u.Override, List: u.List!))
			.ToList();

	private static bool IsClear(SlotRun run, PartPlan plan)
	{
		if (plan.Textures.GroupBy(t => t.Slot).FirstOrDefault(g => g.Count() > 1) is { } twice)
		{
			run.Warning(plan.Part, MessageCode.TextureConflict, plan.Part.Name, twice.Key);
			return false;
		}

		if (plan.Unslotted.FirstOrDefault() is { } unslotted)
		{
			run.Info(ReportSubject.Of(unslotted.Section), MessageCode.TextureSlotLeft, plan.Part.Name, unslotted.Section.Name);

			return false;
		}

		if (plan.Registers.FirstOrDefault(r => r.Texture is null) is { } register)
		{
			run.Info(ReportSubject.Of(register.List), MessageCode.TextureRegisterListLeft, plan.Part.Name, register.List.Name);

			return false;
		}

		if (plan.Unread.FirstOrDefault() is { List: not null } unread)
			return Left(run, plan, plan.Sites[0], unread.Override, unread.List);

		return plan.Sites.All(site => IsMatched(run, plan, site));
	}

	private static bool IsMatched(SlotRun run, PartPlan plan, SkinSite site)
	{
		var unmatched = plan.Textures.FirstOrDefault(t => IsNested(t, site) && !IndependentToggles.Is(t, plan.Sites));

		return unmatched is null || Left(run, plan, site, unmatched.Source, unmatched.List);
	}

	private static bool IsNested(ListedTexture texture, SkinSite site)
	{
		var paths = site.Branches.Select(b => b.Path).ToHashSet();

		return texture.Paths.Any(p => !paths.Contains(p));
	}

	private static bool Left(SlotRun run, PartPlan plan, SkinSite site, IniSection texture, IniSection list)
	{
		run.Info(ReportSubject.Of(texture), MessageCode.TextureListBranchLeft, plan.Part.Name, list.Name, site.List.Name);

		return false;
	}

	private static void Apply(SlotRun run, ComponentSections component, PartPlan plan)
	{
		var own = Own(run, plan.Part, plan.Textures, plan.Registers);

		var sites = plan.Sites.Select(site => (Site: site, Places: site.Branches.Select(b => own.Above(site.PlacementIn(b))).ToList())).ToList();

		foreach (var (site, places) in sites)
			ApplyAt(run, plan, site, places);

		DropCalls(run, plan);

		run.Textures.Done(component, plan.Textures.SelectMany(t => t.Resources.Select(r => new SlotTexture(t.Slot, r, t.Override, null))));
		run.Settled.UnionWith(plan.Textures.SelectMany(t => t.Resources));
	}

	private static void ApplyAt(SlotRun run, PartPlan plan, SkinSite site, List<Placement> places)
	{
		foreach (var (branch, at) in site.Branches.Zip(places))
			Replace(branch, at, Lines(run, plan, site, branch.Path));

		if (plan.Placed.Count > 0)
			run.Edited(site.List, MessageCode.TexturesConverted, plan.Part.Name, plan.Placed.Count);

		run.Edited(site.List, MessageCode.Dropped, $"`run = {TextureLines.SkinTexture}`");
	}

	private static void DropCalls(SlotRun run, PartPlan plan)
	{
		foreach (var register in plan.Registers)
		{
			plan.Part.Body.Remove(register.Call);
			run.Edited(plan.Part, MessageCode.Dropped, $"`run = {register.List.Name}`");
		}
	}

	private static void Replace(SwapBranch branch, Placement at, List<IniNode> lines)
	{
		var skin = SkinSite.SkinRun(branch)!;

		branch.Body.InsertRange(branch.Body.IndexOf(at.Before!), lines);
		branch.Body.Remove(skin);
	}

	private static List<IniNode> Lines(SlotRun run, PartPlan plan, SkinSite site, string path)
	{
		var family = TextureFamily.Zzmi;
		var lines = new List<IniNode>();

		foreach (var slot in SlotTexture.Slots)
		{
			var texture = plan.Placed.FirstOrDefault(t => t.Slot == slot && !IsNested(t, site));

			if (texture?.ResourceAt(path) is { } resource)
				lines.AddRange(TextureLines.Lines(SlotTexture.Swapped(run.Files, slot, resource, texture.Override, hidden: true), family));
			else if (slot == SlotTexture.NormalMap && !plan.LacksNormalMap)
				lines.Add(new IniEntry(family.SlotKey(slot), "ref " + TextureLines.FlatNormalMap));

			if (plan.Placed.FirstOrDefault(t => t.Slot == slot && IsNested(t, site)) is { } toggle)
				lines.AddRange(ToggleLines(run, slot, toggle, family));
		}

		if (lines.Count > 0)
			lines.Add(new IniEntry("run", family.Run));

		return lines;
	}

	private static List<IniNode> ToggleLines(SlotRun run, string slot, ListedTexture toggle, TextureFamily family)
	{
		var swap = new SlotSwap(slot, toggle.Source, toggle.Tree, Hidden: true, Own: toggle.Override is null);

		return TextureLines.SwapLines(swap, toggle.Tree, family, run.Files);
	}

	private sealed record PartPlan(
		IniSection Part,
		List<SkinSite> Sites,
		List<ListedTexture> Textures,
		List<(IniSection Override, IniSection List)> Unread,
		List<TextureSection> Unslotted,
		List<RegisterList> Registers,
		bool LacksNormalMap)
	{
		public List<ListedTexture> Placed { get; } =
			LacksNormalMap ? [.. Textures.Where(t => t.Slot != SlotTexture.NormalMap || t.Override is null)] : Textures;
	}
}
