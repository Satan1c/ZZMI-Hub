using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.SlotFix.Skin;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal static class TextureChecks
{
	public static void Run(SlotRun run, ModFingerprint fingerprint, List<ComponentSections> components)
	{
		foreach (var part in run.Ini.OfKind(IniSectionKind.TextureOverride).ToList())
			Section(run, fingerprint, components, part);
	}

	private static void Section(SlotRun run, ModFingerprint fingerprint, List<ComponentSections> components, IniSection part)
	{
		var (checks, ignored) = Checks(part);
		if (checks.Count == 0)
			return;

		var self = Participates(run, part);
		if (!self && !RunsSetTextures(run, part))
			return;

		if (SkinTextures.Swapping(run, fingerprint, components, part))
			run.Info(ReportSubject.Of(part), MessageCode.TextureChecksKept);
		else
			ReportOrDrop(run, fingerprint, components, part, checks, self, ignored);
	}

	private static void ReportOrDrop(
		SlotRun run, ModFingerprint fingerprint, List<ComponentSections> components, IniSection part, List<ScopedEntry> checks, bool self, bool ignored)
	{
		if (!ignored)
			ReportDeadSwaps(run, fingerprint, part);

		if (run.Options.Fix)
			Drop(run, components, part, checks);
		else
			Report(run, part, checks, self);
	}

	private static void Report(SlotRun run, IniSection part, List<ScopedEntry> checks, bool self)
	{
		var subject = ReportSubject.Of(part, checks.Select(c => c.Entry.Line));
		if (self)
			run.Warning(subject, MessageCode.TextureChecksBreak, checks.Count);
		else
			run.Info(subject, MessageCode.TextureChecksBreak, checks.Count);
	}

	private static bool Participates(SlotRun run, IniSection section) =>
		Reached(section, name => run.Mod.ResolveSection(name)?.Section)
			.Any(e => TextureFamily.All.Any(f => f.Writes(e.Entry.Key) || f.IsRun(e.Entry)));

	private static bool RunsSetTextures(SlotRun run, IniSection section) =>
		Reached(section, name => ModCommandLists.Find(run, name)).Any(e => TextureFamily.All.Any(f => f.IsRun(e.Entry)));

	private static IEnumerable<ScopedEntry> Reached(IniSection section, Func<string, IniSection?> find)
	{
		var seen = new HashSet<IniSection> { section };

		return DepthFirst.Walk(section.Walk(), e => e.Entry.Is("run") && find(e.Entry.ValueCode.Trim()) is { } list && seen.Add(list) ? list.Walk() : []);
	}

	private static void Drop(SlotRun run, List<ComponentSections> components, IniSection part, List<ScopedEntry> checks)
	{
		FlatNormalChecks.Replace(run, components, part, checks);

		foreach (var line in checks)
			line.RemoveWithEmptyBlocks();

		run.Edited(part, MessageCode.TextureChecksDropped, checks.Count);
	}

	private static (List<ScopedEntry> Guarded, bool Ignored) Checks(IniSection part)
	{
		var all = part.Walk().Where("checktextureoverride").Where(e => SlotTexture.IsRegister(e.Entry.ValueCode.Trim())).ToList();
		var guarded = all.Where(e => Guarded(part, e)).ToList();

		return (guarded, guarded.Count < all.Count);
	}

	private static bool Guarded(IniSection part, ScopedEntry check)
	{
		var register = check.Entry.ValueCode.Trim();

		if (check.IsConditional && SkinTextures.IsNormalRegister(register) && LateRegisters.Spares(part, check))
			return false;

		return SlotTexture.GuardsMainTextures(register) || LateRegisters.IsNoise(register) && !LateRegisters.Spares(part, check);
	}

	private static void ReportDeadSwaps(SlotRun run, ModFingerprint fingerprint, IniSection part)
	{
		var dead = run.Ini.OfKind(IniSectionKind.TextureOverride)
			.Where(o => o != part && !run.Known.Contains(o) && o.Walk().Where("this").Any(e => SlotTexture.IsUsable(e.Entry.Value)))
			.Select(o => o.Name)
			.ToList();

		if (dead.Count > 0)
			run.Info(ReportSubject.Of(part), MessageCode.TextureSwapUnchecked, string.Join(", ", dead));
	}
}
