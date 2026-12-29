using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Lines;
using ZZMI_Hub.Tools.SlotFix.NormalMaps;

namespace ZZMI_Hub.Tools.SlotFix.Skin;

internal static class SkinTextures
{
	private const string NormalRegister = "ps-t4";

	public static void Run(SlotRun run, ModFingerprint fingerprint, List<ComponentSections> components)
	{
		foreach (var part in run.Ini.OfKind(IniSectionKind.TextureOverride).ToList())
		{
			if (TextureFamily.All.FirstOrDefault(f => f.Sets(run.Mod, part)) is { } family)
				Settle(run, components, part, family, Swapping(run, fingerprint, components, part));

			MoveAfterSetTextures(run, part);
		}
	}

	private static void Settle(SlotRun run, List<ComponentSections> components, IniSection part, TextureFamily family, bool swapping)
	{
		var skins = TextureLines.SkinRuns(run.Mod, part, family);
		if (skins.Count == 0 || swapping || TextureLines.SetsRegisters(part))
			return;

		if (!BareParts.LacksNormalMap(run, components, part))
			AddFlatNormalMaps(run, part, skins, family);

		foreach (var skin in skins)
			skin.Run.Container.Remove(skin.Run.Entry);

		run.Edited(part, MessageCode.Dropped, $"`run = {skins[0].Run.Entry.ValueCode.Trim()}`");
	}

	private static void AddFlatNormalMaps(SlotRun run, IniSection part, List<ReplacedSkin> skins, TextureFamily family)
	{
		var normals = new NormalMapLines(run.Mod, part);
		var bodies = skins.Where(s => !normals.MayReach(s.Body, s.Scope)).Select(s => s.Body).Distinct().ToList();

		foreach (var body in bodies)
			AddFlatNormalMap(run, part, body, family);
	}

	private static void MoveAfterSetTextures(SlotRun run, IniSection part)
	{
		foreach (var skin in PartDrawSite.Walk(run.Mod, part).Where(e => TextureLines.IsSkinRun(e.Entry)).ToList())
		{
			var set = skin.Container.FindIndex(n => n is IniEntry e && TextureFamily.All.Any(f => f.IsRun(e)));
			if (set < 0 || set < skin.Container.IndexOf(skin.Entry))
				continue;

			skin.Container.Remove(skin.Entry);
			skin.Container.Insert(set, skin.Entry);
			run.Edited(part, MessageCode.SkinRunMoved, $"`run = {skin.Entry.ValueCode.Trim()}`");
		}
	}

	internal static void AddFlatNormalMap(SlotRun run, IniSection part, List<IniNode> body, TextureFamily family)
	{
		var line = new IniEntry(family.SlotKey(SlotTexture.NormalMap), "ref " + TextureLines.FlatNormalMap);
		var later = body.FindIndex(n => n is IniEntry e && family.SlotOf(e.Key) is { } slot && IsAfterNormalMap(slot));
		var last = body.FindLastIndex(n => n is IniEntry e && family.SlotOf(e.Key) is not null);
		var index = later >= 0 ? later : last + 1;
		if (last < 0 && body == part.Body)
			index = body.FindLastIndex(n => n is IniEntry e && OverrideKeys.IsSetting(e.Key)) + 1;

		if (body.FindIndex(NormalMapLines.IsInBlock) is >= 0 and var own && own < index)
			index = own;

		body.Insert(index, line);

		run.Edited(part, MessageCode.Added, $"`{line}`");
	}

	private static bool IsAfterNormalMap(string slot) =>
		Array.IndexOf(SlotTexture.Slots, slot) > Array.IndexOf(SlotTexture.Slots, SlotTexture.NormalMap);

	internal static List<IniNode> BodyWithRun(SlotRun run, IniSection part, TextureFamily family) =>
		PartDrawSite.Scope(run.Mod, part).Select(s => s.Body).FirstOrDefault(b => b.OfType<IniEntry>().Any(family.IsRun)) ?? part.Body;

	internal static bool HasNormalMap(ModContext mod, IniSection part) =>
		TextureLines.IsSet(mod, part, SlotTexture.NormalMap) || PartDrawSite.Walk(mod, part).Any(e => IsNormalRegister(e.Entry.Key));

	internal static bool IsNormalRegister(string key) => key.Equals(NormalRegister, StringComparison.OrdinalIgnoreCase);

	internal static bool Swapping(SlotRun run, ModFingerprint fingerprint, List<ComponentSections> components, IniSection part)
	{
		var owners = components.Where(c => c.Ib.Contains(part)).ToList();
		if (owners.Count == 0)
			return fingerprint.Overrides.Any(o => o.Ref.Kind == HashKind.Texture && IsSwap(run, o.Override.Section));

		return owners.Any(c => c.Textures.Any(t => !run.Textures.IsKept(t.Section) && IsSwap(run, t.Section)));
	}

	private static bool IsSwap(SlotRun run, IniSection section) =>
		run.Ini.Sections.Contains(section) && PartDrawSite.Reach(run.Mod, section).Where("this").Any(e => SlotTexture.IsUsable(e.Entry.Value));
}
