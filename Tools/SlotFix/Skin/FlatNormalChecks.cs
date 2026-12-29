using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Lines;
using ZZMI_Hub.Tools.SlotFix.NormalMaps;

namespace ZZMI_Hub.Tools.SlotFix.Skin;

internal static class FlatNormalChecks
{
	public static void Replace(SlotRun run, List<ComponentSections> components, IniSection part, List<ScopedEntry> checks)
	{
		var normal = checks.Where(IsNormalBeforeDraw).ToList();
		if (normal.Count == 0 || BareParts.LacksNormalMap(run, components, part))
			return;

		var family = TextureFamily.Reached(run.Mod, part);
		var always = normal.Exists(e => !e.IsConditional);
		var bodies = (always ? BodiesWithRun(run, part, family) : normal.Select(e => e.Container)).Distinct().ToList();

		var normals = new NormalMapLines(run.Mod, part);
		var bare = bodies.FindAll(b => !normals.MayReach(b, ScopeOf(run, part, b)));

		if (always && new BareDraws(run.Mod, family, bare).Exist(part))
			AddWithRun(run, part, family);
		else
			bare.ForEach(b => SkinTextures.AddFlatNormalMap(run, part, b, family));
	}

	private static void AddWithRun(SlotRun run, IniSection part, TextureFamily family)
	{
		var line = TextureLines.FlatLine(family);
		var first = part.Body.Find(n => n is IniConditional || n is IniEntry e && !OverrideKeys.IsSetting(e.Key));
		var index = first is null ? part.Body.Count : part.Body.IndexOf(TextureLines.WithComment(part.Body, first));

		part.Body.InsertRange(index, [line, new IniEntry("run", family.Run)]);
		run.Edited(part, MessageCode.Added, $"`{line}`");
	}

	private static IReadOnlyList<BranchScope> ScopeOf(SlotRun run, IniSection part, List<IniNode> body) =>
		TextureLines.ScopedWalk(run.Mod, part).FirstOrDefault(e => e.Container == body)?.Scope ?? [];

	private static bool IsNormalBeforeDraw(ScopedEntry check) =>
		SkinTextures.IsNormalRegister(check.Entry.ValueCode.Trim()) && !check.Entry.Modifiers.Contains("post", StringComparer.OrdinalIgnoreCase);

	private static List<List<IniNode>> BodiesWithRun(SlotRun run, IniSection part, TextureFamily family)
	{
		var runs = PartDrawSite.Walk(run.Mod, part).Where(e => family.Reaches(run.Mod, part, e.Entry)).ToList();

		return runs.Count > 0 && runs.All(e => e.IsConditional)
			? [.. runs.Select(e => e.Container)]
			: [SkinTextures.BodyWithRun(run, part, family)];
	}
}
