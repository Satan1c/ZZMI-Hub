using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.Shared.Planning;

public sealed class ComponentHashUpdate(string step)
{
	public void Update(ModContext mod, OverrideMatch match, ComponentSnapshot latest)
	{
		var written = AuthorRanges.Of(match, latest);

		UpdateHash(mod, match, latest);
		if (ReadsPartRanges(match))
			UpdateIndexRange(mod, match, latest);

		foreach (var (branch, moved) in written.Updates)
			UpdateCondition(mod, match, branch, moved);
	}

	public IReadOnlySet<ComponentMatch> WarnOfRanges(ModContext mod, ModPlan plan)
	{
		var left = new HashSet<ComponentMatch>();

		foreach (var match in plan.Fingerprint.Overrides)
		{
			if (plan.For(match.Component) is not { IsSplit: false, Single.Latest: { } latest })
				continue;

			foreach (var condition in AuthorRanges.Of(match, latest).Unclear)
			{
				left.Add(match.Component);
				mod.Report.Warning(step, ReportSubject.Of(match.Override.Section), MessageCode.PartConditionNotUpdated, match.Component.Owner, condition);
			}
		}

		return left;
	}

	public static bool CanUpdate(OverrideMatch match, ComponentSnapshot latest) =>
		ComponentHashes.Of(latest, match.Ref) is not null
		&& (!ReadsPartRanges(match) || match.Override.PartRefs.All(r => NewPart(match, latest, r) is not null))
		&& AuthorRanges.Of(match, latest).Unclear.Count == 0;

	public static bool ReadsPartRanges(OverrideMatch match) =>
		match.Ref.Kind == HashKind.Ib
		|| match.Ref.Kind == HashKind.Blend
			&& (match.Override.MatchFirstIndex is not null || PartBranches.IndexedPassChain(match.Override.Section) is not null);

	private void UpdateHash(ModContext mod, OverrideMatch match, ComponentSnapshot latest)
	{
		var section = match.Override.Section;
		var current = match.Override.Hash!;
		var updated = ComponentHashes.Of(latest, match.Ref);

		if (updated is null)
		{
			mod.Report.Warning(step, ReportSubject.Of(section), MessageCode.NoCounterpart, $"{match.Ref.Kind} {current}", latest.Name);
			return;
		}

		if (updated.Equals(current, StringComparison.OrdinalIgnoreCase))
			return;

		section.SetSetting("hash", updated);
		mod.IniEdited(step, ReportSubject.Of(section), MessageCode.HashUpdated, match.Ref.Kind, current, updated);
	}

	private void UpdateIndexRange(ModContext mod, OverrideMatch match, ComponentSnapshot latest)
	{
		var refs = match.Override.PartRefs;
		if (refs.Count == 0)
			return;

		var section = match.Override.Section;

		var branches = PartBranches.Branches(section);

		var updates = refs
			.Select((r, i) => (Ref: r, Branch: r.Location == PartLocation.Branch ? branches[i].Branch : null, NewPart: NewPart(match, latest, r)))
			.ToList();

		foreach (var (partRef, branch, newPart) in updates)
		{
			if (newPart is null)
			{
				mod.Report.Warning(step, ReportSubject.Of(section), MessageCode.FirstIndexMatchesNoPart, partRef.FirstIndex, latest.Name);
				continue;
			}

			if (branch is not null)
				UpdateBranch(mod, match, newPart, partRef, branch);
			else
				UpdateTopLevel(mod, match, newPart, partRef);
		}
	}

	private static PartSnapshot? NewPart(OverrideMatch match, ComponentSnapshot latest, PartRef partRef) =>
		match.Ref.Component.Parts.FirstOrDefault(p => p.FirstIndex == partRef.FirstIndex) is { } old ? ComponentHashes.Part(latest, old.Class) : null;

	private void UpdateTopLevel(ModContext mod, OverrideMatch match, PartSnapshot newPart, PartRef partRef)
	{
		var section = match.Override.Section;
		if (newPart.FirstIndex != partRef.FirstIndex)
		{
			section.SetSetting("match_first_index", newPart.FirstIndex.ToString());
			mod.IniEdited(step, ReportSubject.Of(section), MessageCode.FirstIndexUpdated, newPart.Class, partRef.FirstIndex, newPart.FirstIndex);
		}

		if (partRef.IndexCount is { } count && newPart.IndexCount is { } newCount && count != newCount)
		{
			section.SetSetting("match_index_count", newCount.ToString(), after: "match_first_index");
			mod.IniEdited(step, ReportSubject.Of(section), MessageCode.IndexCountUpdated, newPart.Class, count, newCount);
		}
	}

	private void UpdateBranch(ModContext mod, OverrideMatch match, PartSnapshot newPart, PartRef partRef, IniBranch branch)
	{
		var section = match.Override.Section;
		var updated = PartBranches.Condition(newPart.FirstIndex, newPart.IndexCount);
		if (branch.Condition == updated)
			return;

		branch.Condition = updated;
		if (newPart.FirstIndex != partRef.FirstIndex)
			mod.IniEdited(step, ReportSubject.Of(section), MessageCode.FirstIndexUpdated, newPart.Class, partRef.FirstIndex, newPart.FirstIndex);
		if (partRef.IndexCount is { } oldCount && newPart.IndexCount is { } newCount && oldCount != newCount)
			mod.IniEdited(step, ReportSubject.Of(section), MessageCode.IndexCountUpdated, newPart.Class, oldCount, newCount);
	}

	private void UpdateCondition(ModContext mod, OverrideMatch match, IniBranch branch, MovedCondition moved)
	{
		if (branch.Condition == moved.Text)
			return;

		branch.Condition = moved.Text;

		foreach (var number in moved.Numbers.Where(number => number.New != number.Old))
		{
			var code = number.IsCount ? MessageCode.IndexCountUpdated : MessageCode.FirstIndexUpdated;
			mod.IniEdited(step, ReportSubject.Of(match.Override.Section), code, number.Part, number.Old, number.New);
		}
	}
}
