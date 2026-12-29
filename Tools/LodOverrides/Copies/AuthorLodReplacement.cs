using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.LodOverrides.Levels;
using ZZMI_Hub.Tools.Shared.Ini.Renames;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.LodOverrides.Copies;

internal static class AuthorLodReplacement
{
	public static bool Clear(ModContext mod, string step, LodSites sites, IniSection original, List<Located> existing, int level)
	{
		var authored = existing.Where(l => !AuthorLodSections.IsHubCopyOfAny(mod.Ini, l.Section, level)).ToList();
		var deviations = authored.Select(l => (Section: l.Section, Reason: AuthorLodSections.Deviation(mod.Ini, l.Section, original))).ToList();
		foreach (var (section, reason) in deviations.Where(d => d.Reason is not null))
			mod.Report.Warning(step, ReportSubject.Of(section), MessageCode.LodAuthorSectionKept, reason!, level);

		if (deviations.Any(d => d.Reason is not null))
			return false;

		foreach (var located in authored)
		{
			ReportReplaced(step, sites, located, level);
			SectionRemoval.Remove(located.Owner.Ini, located.Section);
		}

		SweepUnused(mod, step, authored.Select(l => l.Section).ToList());

		return authored.Count == existing.Count;
	}

	private static void ReportReplaced(string step, LodSites sites, Located located, int level)
	{
		var subject = ReportSubject.Of(located.Section);
		if (sites.LevelOf(located) is { } earlier && earlier != level)
			located.Owner.IniEdited(step, subject, MessageCode.LodSharedHashReplaced, earlier, level);
		else
			located.Owner.IniEdited(step, subject, MessageCode.LodAuthorSectionReplaced, level);
	}

	private static void SweepUnused(ModContext mod, string step, List<IniSection> removed)
	{
		var lists = removed.SelectMany(s => s.Body.OfType<IniEntry>().Where(e => e.Is("run")))
			.Select(e => mod.Ini.Find(e.ValueCode.Trim()))
			.OfType<IniSection>()
			.Where(s => s.Kind == IniSectionKind.CommandList)
			.Distinct()
			.ToList();
		var dropped = Drop(mod, step, lists);

		var resources = removed.Concat(dropped).SelectMany(s => s.Walk().Where(l => AuthorLodSections.IsVertexBuffer(l.Entry.Key)))
			.Select(l => mod.Ini.Find(ModAnalysis.ResourceName(l.Entry.ValueCode)))
			.OfType<IniSection>()
			.Where(s => s.Kind == IniSectionKind.Resource)
			.Distinct()
			.ToList();
		Drop(mod, step, resources);
	}

	private static List<IniSection> Drop(ModContext mod, string step, List<IniSection> candidates)
	{
		var dropped = new List<IniSection>();
		if (mod.Ini.Namespace is not null)
			return dropped;

		foreach (var section in Unreferenced(mod, candidates))
		{
			SectionRemoval.RemoveUnused(mod.Ini, section);
			mod.IniEdited(step, ReportSubject.Of(section), MessageCode.UnusedResourceRemoved);
			dropped.Add(section);
		}

		return dropped;
	}

	private static List<IniSection> Unreferenced(ModContext mod, List<IniSection> candidates) =>
		Unreferenced(mod.Workspace.Mods, Unreferenced([mod], candidates));

	private static List<IniSection> Unreferenced(IReadOnlyList<ModContext> mods, List<IniSection> candidates)
	{
		if (candidates.Count == 0)
			return [];

		var references = new NameReferences(mods, new HashSet<IniSection>());

		return candidates.Where(s => !references.Live(s) && !references.InComments(s)).ToList();
	}
}
