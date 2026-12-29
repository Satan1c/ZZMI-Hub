using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.DhashFilter.Draws;
using ZZMI_Hub.Tools.DhashFilter.Textures;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.DhashFilter.Filters;

internal sealed class Conversion(ModContext mod, string step)
{
	public void Apply(ConversionPlan plan)
	{
		var converted = plan.Converted.ToList();
		var filters = new Sections(mod);
		foreach (var (line, answer) in converted)
			Bind(line.Entry, filters.NameFor(line.Section, answer.Value!));

		foreach (var missing in plan.MissingRuns)
			AddRuns(missing);

		foreach (var run in plan.FinishedRuns)
			Remove(run);

		Report(converted);
	}

	private static void Bind(IniEntry entry, string filter)
	{
		entry.Key = TextureKeys.FilterBinding(filter);

		var resource = entry.ValueCode.Trim();
		if (ModAnalysis.ResourceName(resource) == resource)
			entry.Value = "ref " + entry.Value;
	}

	private void Remove(ScopedEntry run)
	{
		var own = run.Section.Walk().First(line => line.Entry == run.Entry);
		own.RemoveWithEmptyBlocks();
		EmptyTails.Trim(own);

		mod.SectionEdited(run.Section, step, ReportSubject.Of(run.Section, run.Entry), MessageCode.FilterSetTexturesDropped, run.Entry.ValueCode.Trim());
	}

	private void AddRuns(MissingRuns missing)
	{
		if (missing.LacksSnapshot)
			AddSnapshot(missing.First);

		if (missing.LacksRestore)
			AddRestore(missing.Section);
	}

	private void AddSnapshot(ScopedEntry first)
	{
		var body = first.Section.Body;
		body.RemoveAll(node => node is IniEntry entry && TextureKeys.IsSnapshot(entry));
		body.Insert(body.IndexOf(MissingRuns.TopNodeOf(first)), new IniEntry("run", TextureKeys.SnapshotRun));

		var before = first.Entry.Is("run") ? first.Entry.ToString() : first.Entry.Key;
		mod.SectionEdited(first.Section, step, ReportSubject.Of(first.Section, first.Entry), MessageCode.FilterSnapshotAdded, before);
	}

	private void AddRestore(IniSection section)
	{
		var last = section.Body.FindLastIndex(node => node is IniEntry or IniConditional);
		section.Body.Insert(last + 1, new IniEntry("run", TextureKeys.RestoreRun, ["post"]));

		mod.SectionEdited(section, step, ReportSubject.Of(section), MessageCode.FilterRestoreAdded);
	}

	private void Report(IEnumerable<PlannedLine> converted)
	{
		foreach (var lines in converted.Select(c => c.Line.Section).GroupBy(mod.OwnerOf))
			mod.SectionEdited(lines.First(), step, null, MessageCode.TextureLinesFiltered, lines.Count());
	}
}
