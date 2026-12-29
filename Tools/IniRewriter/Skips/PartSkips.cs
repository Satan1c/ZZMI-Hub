using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;
using ZZMI_Hub.Tools.Shared.Ini.Skips;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.IniRewriter.Skips;

internal sealed class PartSkips(ModContext mod, string step, FixerIndex? index, SkipRemoval removal, HeldSections held)
{
	public void Move(SkipComponent component)
	{
		var gameDraws = !component.HidesEveryPart();

		foreach (var part in component.Ib)
			Move(component, part, gameDraws);
	}

	private void Move(SkipComponent component, OverrideInfo part, bool gameDraws)
	{
		var section = part.Section;
		var skips = part.Entries.Where(line => ComponentBlend.IsSkip(line.Entry) && line.Section == section).ToList();
		if (skips.Count == 0)
			return;

		if (TargetOf(component, part) is not { } target || IsHeld(part))
		{
			if (gameDraws && SkipComponent.Draws(part))
				ReportLeft(section);

			return;
		}

		if (!StaysTheSame(part, skips, target))
			ReportLeft(section);
		else if (BlendCoverage.CoversRange(mod, target.Blend, target.First, target.Count))
			removal.Remove(skips);
		else if (OnlyHides(part))
			Rekey(component, section, target);
		else
			Extract(component, section, skips, target);
	}

	private static SkipTarget? TargetOf(SkipComponent component, OverrideInfo part)
	{
		var known = component.PartAt(part.MatchFirstIndex);

		return component.Blend is { } blend && part.MatchFirstIndex is { } first && (part.MatchIndexCount ?? known?.IndexCount) is { } count
			? new SkipTarget(blend, first, count, known?.Class)
			: null;
	}

	private void ReportLeft(IniSection section) =>
		mod.Report.AddMissing(new ReportEntry(ReportLevel.Info, step, Message.Of(MessageCode.SkipLeftOnPart), ReportSubject.Of(section)));

	private bool IsHeld(OverrideInfo part) => OnlyHides(part) ? held.Holds(part.Section) : held.IsNamed(part.Section);

	private static bool OnlyHides(OverrideInfo part) =>
		SkipOnlySections.OnlyHides(part.Section)
		|| !SkipComponent.Draws(part) && Candidates.IsCandidate(part.Section) && Candidates.Skips(part.Section);

	private bool StaysTheSame(OverrideInfo part, List<ScopedEntry> skips, SkipTarget target) =>
		SkipConditions.HoldEarlier(mod, skips)
		&& (index is null || SharedBuffers.MeanTheSame(index, part.Hash!, target.Blend, target.First, target.Count));

	private void Rekey(SkipComponent component, IniSection section, SkipTarget target)
	{
		var from = section.Name;
		var name = NameFor(component, section, target);

		section.Body.RemoveAll(n => n is IniEntry entry && !EffectlessSections.IsMatchKey(entry) && !ComponentBlend.IsSkip(entry));
		section.Set("hash", target.Blend);
		section.Set("match_index_count", target.Count.ToString(), after: "match_first_index");
		mod.Ini.Rename(section, name);

		mod.IniEdited(step, ReportSubject.Of(section), MessageCode.SkipMovedToBlend, from);
	}

	private void Extract(SkipComponent component, IniSection section, List<ScopedEntry> skips, SkipTarget target)
	{
		var moved = new IniSection(NameFor(component, section, target));
		moved.Body.AddRange(SkipLines.Only(section.Body));
		moved.Set("hash", target.Blend);
		moved.Set("match_index_count", target.Count.ToString(), after: "match_first_index");

		foreach (var line in skips)
		{
			line.RemoveWithEmptyBlocks();
			EmptyTails.Trim(line);
		}

		mod.Ini.InsertAfter(section, moved);
		mod.IniEdited(step, ReportSubject.Of(moved), MessageCode.SkipMovedToBlend, section.Name);
	}

	private string NameFor(SkipComponent component, IniSection section, SkipTarget target)
	{
		var name = SectionNames.ForBlend(section, target.Class, component.Parts is [_]);
		if (mod.Ini.Find(name) is { } taken && IsEmptyBlend(taken, target.Blend))
			SectionRemoval.Remove(mod.Ini, taken);

		return SectionNames.Unique(mod.Ini, name);
	}

	private bool IsEmptyBlend(IniSection section, string blend) =>
		SkipComponent.HasBlendHash(section, blend)
		&& section.Body.All(n => n is IniBlank or IniComment || n is IniEntry entry && EffectlessSections.IsMatchKey(entry))
		&& !held.Holds(section);

	private sealed record SkipTarget(string Blend, int First, int Count, string? Class);
}
