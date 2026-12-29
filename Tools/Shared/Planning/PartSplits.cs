using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Ini.Skips;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.Shared.Planning;

public static class PartSplits
{
	public static void Apply(ModContext mod, FixerIndex index, string step, OverrideMatch match, ComponentPlan plan, ComponentSnapshot latest)
	{
		if (match.Ref.Kind is not (HashKind.Ib or HashKind.Blend) || ComponentHashes.Of(latest, match.Ref) is not { } hash)
			return;

		foreach (var partRef in match.Override.PartRefs.Where(r => r.Location == PartLocation.TopLevel))
			Split(mod, index, step, match, plan, latest, hash, partRef);
	}

	private static void Split(
		ModContext mod, FixerIndex index, string step, OverrideMatch match, ComponentPlan plan, ComponentSnapshot latest, string hash, PartRef partRef)
	{
		if (match.Ref.Component.Parts.FirstOrDefault(p => p.FirstIndex == partRef.FirstIndex) is not { } old)
			return;

		var kept = ComponentHashes.Part(latest, old.Class);
		var added = NewParts(match, plan, latest, old.Class);
		if (kept is null || added.Count == 0)
			return;

		var section = match.Override.Section;
		Count(mod, step, section, partRef, kept);
		if (BlendCoverage.CoversOwned(mod, match.Override) || SkippedInRange(mod, match, latest, old, kept))
			return;

		var retextured = RetexturedParts.Contains(mod, index, match, plan, old, kept);
		IEnumerable<IniSection> present = retextured ? mod.Plan(index).Fingerprint.Overrides.Select(o => o.Override.Section) : mod.Ini.Sections;

		Add(mod, step, plan, section, old, hash, [.. added.Where(p => !Drawn(present, match, latest, p))], retextured);
	}

	private static bool SkippedInRange(ModContext mod, OverrideMatch match, ComponentSnapshot latest, PartSnapshot old, PartSnapshot kept)
	{
		var always = SkipsOf(match.Override.Section).Count > 0;

		return match.Ref.Kind == HashKind.Ib
			&& (IsSkipped(mod, match.Ref.Component.Blend, old, always) || IsSkipped(mod, latest.Blend, kept, always));
	}

	private static bool IsSkipped(ModContext mod, string? blend, PartSnapshot part, bool always) =>
		blend is not null
		&& (always
			? BlendCoverage.CoversRange(mod, blend, part.FirstIndex, part.IndexCount)
			: BlendCoverage.SkipsInRange(mod, blend, part.FirstIndex, part.IndexCount));

	private static List<IniNode> SkipsOf(IniSection section) =>
		[.. SkipLines.Only(section.Body).Where(node => node is not IniEntry entry || !EffectlessSections.IsMatchKey(entry))];

	private static List<PartSnapshot> NewParts(OverrideMatch match, ComponentPlan plan, ComponentSnapshot latest, string oldClass)
	{
		var known = match.Ref.Component.Parts.Select(p => p.Class).ToHashSet(StringComparer.OrdinalIgnoreCase);

		return Reached(plan, oldClass)
			.Where(c => !known.Contains(c))
			.Order(StringComparer.OrdinalIgnoreCase)
			.Select(c => ComponentHashes.Part(latest, c))
			.OfType<PartSnapshot>()
			.ToList();
	}

	private static bool Drawn(IEnumerable<IniSection> sections, OverrideMatch match, ComponentSnapshot latest, PartSnapshot part)
	{
		var section = match.Override.Section;
		var namesOld = match.Ref.Component.Parts.Any(p => p.FirstIndex == part.FirstIndex);

		return sections.Any(s =>
			s != section && s.Setting("match_first_index")?.Trim() == part.FirstIndex.ToString()
			&& (HasHash(s, latest.Ib) || (!namesOld && HasHash(s, section.Setting("hash")!))));
	}

	private static bool HasHash(IniSection section, string hash) =>
		string.Equals(section.Setting("hash")?.Trim(), hash.Trim(), StringComparison.OrdinalIgnoreCase);

	private static IEnumerable<string> Reached(ComponentPlan plan, string oldClass)
	{
		IEnumerable<string> classes = [oldClass];

		foreach (var step in plan.Path.Steps)
		{
			var flows = step.Component.Targets[0].Parts;
			classes = classes.SelectMany(c => flows.Where(f => f.From == c).Select(f => f.To).DefaultIfEmpty(c)).Distinct();
		}

		return classes;
	}

	private static void Count(ModContext mod, string step, IniSection section, PartRef partRef, PartSnapshot kept)
	{
		if (partRef.IndexCount is not null || kept.IndexCount is not { } count)
			return;

		section.SetSetting("match_index_count", count.ToString(), after: "match_first_index");
		mod.IniEdited(step, ReportSubject.Of(section), MessageCode.Added, $"`match_index_count = {count}`");
	}

	private static void Add(
		ModContext mod, string step, ComponentPlan plan, IniSection section, PartSnapshot old, string hash, List<PartSnapshot> added, bool retextured)
	{
		var code = retextured ? MessageCode.RetexturedSectionAdded : MessageCode.SkipSectionAdded;
		var anchor = section;

		foreach (var part in added)
		{
			var lines = retextured ? RetexturedParts.CommonLines(section) : HidingLines(section);
			if (lines.Count == 0)
				return;

			var name = Naming.Unique(Naming.ForPart(section.Name, old.Class, part.Class), n => mod.Ini.Find(n) is not null);
			var made = PartSection(name, hash, part, lines);

			mod.Ini.InsertAfter(anchor, made);
			mod.IniEdited(step, ReportSubject.Of(made), code, plan.Match.Owner, part.Class);
			anchor = made;
		}
	}

	private static List<IniNode> HidingLines(IniSection section) =>
		SkipsOf(section) is { Count: > 0 } skips ? skips : [new IniEntry("handling", "skip")];

	private static IniSection PartSection(string name, string hash, PartSnapshot part, List<IniNode> lines)
	{
		var section = new IniSection(name);

		section.Body.Add(new IniEntry("hash", hash));
		section.Body.Add(new IniEntry("match_first_index", part.FirstIndex.ToString()));
		if (part.IndexCount is { } count)
			section.Body.Add(new IniEntry("match_index_count", count.ToString()));

		section.Body.AddRange(lines);
		return section;
	}
}
