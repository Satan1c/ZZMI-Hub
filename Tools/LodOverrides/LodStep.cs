using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.LodOverrides.Buffers;
using ZZMI_Hub.Tools.LodOverrides.Copies;
using ZZMI_Hub.Tools.LodOverrides.Levels;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Ini.Skips;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.LodOverrides;

public sealed class LodStep(FixerIndex index, bool separateInis = false) : IModStep
{
	public string Name => ToolIds.Lod;

	public void Apply(ModContext mod)
	{
		LegacyLodNames.Rename(mod, Name);

		var fingerprint = ModFingerprint.Of(mod, index);
		foreach (var outdated in fingerprint.Components.Where(c => !c.IsLatest && c.Character.Lods.Count > 0))
			mod.Report.Warning(Name, new ReportSubject(outdated.Owner), MessageCode.LodNeedsUpdatedHashes, outdated.Version);

		var reported = new HashSet<(string Owner, int Level)>();
		var bindings = new Bindings(mod, Name, new BlendOwners(fingerprint.Overrides));
		var sites = new LodSites(mod, Name, index, separateInis);
		foreach (var match in fingerprint.Overrides.Where(m => m.Component.IsLatest))
		{
			foreach (var level in match.Component.Character.Lods)
				AddLevel(mod, sites, match, level, reported, bindings);
		}

		bindings.WarnUnbound();
		sites.Finish();
		SharedHashPriority.Apply(mod, index, Name);
	}

	private void AddLevel(ModContext mod, LodSites sites, OverrideMatch match, LodLevel level, HashSet<(string Owner, int Level)> reported, Bindings bindings)
	{
		var owner = match.Component.Owner;
		if (LodMesh.Of(match.Component, level) is not { } lod)
		{
			if (reported.Add((owner, level.Level)))
				mod.Report.Info(Name, new ReportSubject(owner), MessageCode.NoLodMesh, level.Level);
			return;
		}

		var section = match.Override.Section;
		if (LodTarget.For(match, lod) is not { } target)
		{
			mod.Report.Info(Name, ReportSubject.Of(section), MessageCode.NoCounterpart, match.Component.Component, $"LoD{level.Level}");
			return;
		}

		if (target.Matches(section))
			return;

		var existing = sites.Existing(target);
		if (FindOurs(mod.Ini, section, target, existing, level.Level) is { } found)
		{
			var ours = sites.Reconnect(found, section);
			sites.Note(level.Level, ours);
			Rebind(ours, match, lod, level.Level, bindings);
			return;
		}

		if (PartCopies(mod.Ini, sites, section, target) is { Count: > 0 } parts)
		{
			foreach (var part in parts)
				sites.Note(level.Level, part);
			return;
		}

		PlaceCopy(mod, sites, match, lod, target, existing, level.Level, bindings);
	}

	private static Located? FindOurs(IniDocument ini, IniSection section, LodTarget target, List<Located> existing, int level) =>
		existing.FirstOrDefault(l => AuthorLodSections.IsHubCopy(section, l.Section, level))
		?? (target.IsMerged
			? LodTwins.Others(existing, LodTwins.CopiesIn(ini, section, existing)).FirstOrDefault()
			: null);

	private static List<Located> PartCopies(IniDocument ini, LodSites sites, IniSection section, LodTarget target)
	{
		var parts = sites.ExistingParts(target);
		var others = LodTwins.Others(parts, LodTwins.CopiesIn(ini, section, parts));

		return target.IsCoveredBy(others.Select(l => l.Section)) ? others : [];
	}

	private void PlaceCopy(ModContext mod, LodSites sites, OverrideMatch match, ComponentSnapshot lod, LodTarget target, List<Located> existing, int level, Bindings bindings)
	{
		if (sites.HomeFor(level, existing) is not { } home)
			return;

		var section = match.Override.Section;
		var hidden = HiddenParts.IsHidden(mod, match.Override);

		if (hidden && !section.Body.OfType<IniEntry>().Any(ComponentBlend.IsSkip))
			return;

		var twins = LodTwins.CopiesIn(mod.Ini, section, existing);
		var others = LodTwins.Others(existing, twins);
		if (hidden && others.Any(l => IsCopyOfOtherLevel(sites, section, l)))
			return;

		var at = home != mod ? PlaceIn(home.Ini, mod.Ini, section, others, twins) : -1;
		if (others.Count > 0 && !AuthorLodReplacement.Clear(mod, Name, sites, section, others, level))
			return;

		var copy = target.IsMerged
			? MergedCopy(mod, sites, match, lod, section, target, level, bindings)
			: Copy(sites, section, target, hidden ? null : bindings.ListFor(match, lod, level, SharedCommands.Ensure(mod, Name, section)), level);

		Place(mod, home, section, copy, at);
		sites.Note(level, new Located(home, copy));
		home.IniEdited(Name, ReportSubject.Of(copy), MessageCode.LodAdded, match.Component.Owner, level);
	}

	private static bool IsCopyOfOtherLevel(LodSites sites, IniSection section, Located located) =>
		sites.LevelOf(located) is { } level && AuthorLodSections.IsHubCopy(section, located.Section, level);

	private static int PlaceIn(IniDocument home, IniDocument main, IniSection original, List<Located> others, List<TwinCopy> twins)
	{
		if (others.Count > 0)
			return home.Sections.IndexOf(others[0].Section);

		var at = main.Sections.IndexOf(original);
		var next = twins.FirstOrDefault(t => main.Sections.IndexOf(t.Twin) > at);

		return next is null ? -1 : home.Sections.IndexOf(next.Copy.Section);
	}

	private static void Place(ModContext mod, ModContext home, IniSection original, IniSection copy, int at)
	{
		if (at >= 0)
			home.Ini.Sections.Insert(Math.Min(at, home.Ini.Sections.Count), copy);
		else if (home == mod)
			mod.Ini.InsertAfter(LastCopy(mod.Ini, original), copy);
		else
			home.Ini.Sections.Add(copy);
	}

	private static IniSection MergedCopy(ModContext mod, LodSites sites, OverrideMatch match, ComponentSnapshot lod, IniSection section, LodTarget target, int level, Bindings bindings)
	{
		bindings.SkipMerged(match, lod, level);
		var copy = CopyMerged(sites, section, target, level, AuthorHiddenParts.In(mod.Ini, sites, target, level));
		bindings.BindMerged(match, lod, level, copy);

		return copy;
	}

	private void Rebind(Located ours, OverrideMatch match, ComponentSnapshot lod, int level, Bindings bindings)
	{
		var (owner, copy) = ours;
		var commands = match.Override.Section.Value("run");
		if (commands is null || !commands.Equals(copy.Value("run"), StringComparison.OrdinalIgnoreCase))
			return;

		var bound = bindings.ListFor(match, lod, level, commands);
		if (bound == commands)
			return;

		copy.Set("run", bound!);
		owner.IniEdited(Name, ReportSubject.Of(copy), MessageCode.LodRebound, match.Component.Owner, level);
	}

	private static IniSection CopyMerged(LodSites sites, IniSection original, LodTarget target, int level, List<IniSection> hiding)
	{
		var copy = CopyOfSettings(sites, original, target, level);

		copy.Body.AddRange(original.Body.OfType<IniConditional>().Select(block => block.Clone()));
		foreach (var (partRef, branch) in PartBranches.Branches(copy))
		{
			if (target.Branches!.TryGetValue(partRef.FirstIndex, out var range) && AuthorHiddenParts.Cover(hiding, range))
				AuthorHiddenParts.Empty(branch);

			branch.Condition = target.Rewrite(branch.Condition!);
		}

		return copy;
	}

	private static IniSection CopyOfSettings(LodSites sites, IniSection original, LodTarget target, int level)
	{
		var copy = new IniSection(sites.UniqueName(SectionNames.LodCopy(original.Name, level)));
		copy.Body.AddRange(original.Body.OfType<IniEntry>().Where(e => OverrideKeys.IsSetting(e.Key)).Select(e => e.Clone()));
		copy.SetSetting("hash", target.Hash);

		return copy;
	}

	private static IniSection Copy(LodSites sites, IniSection original, LodTarget target, string? commands, int level)
	{
		var copy = CopyOfSettings(sites, original, target, level);

		if (target.FirstIndex is { } first)
			copy.SetSetting("match_first_index", first.ToString(), after: "hash");
		if (target.IndexCount is { } count && copy.Value("match_index_count") is not null)
			copy.Set("match_index_count", count.ToString());
		if (commands is not null)
			copy.Body.Add(new IniEntry("run", commands));

		return copy;
	}

	private static IniSection LastCopy(IniDocument ini, IniSection original) =>
		ini.Sections.LastOrDefault(s => s.Name.StartsWith(SectionNames.LodCopyPrefix(original.Name), StringComparison.OrdinalIgnoreCase)) ?? original;
}

internal sealed record LodTarget(string Hash, int? FirstIndex, int? IndexCount, Dictionary<int, (int First, int? Count)>? Branches = null)
{
	public bool IsMerged => Branches is not null;

	public static LodTarget? For(OverrideMatch match, ComponentSnapshot lod)
	{
		if (ComponentHashes.Of(lod, match.Ref) is not { } hash)
			return null;

		if (!ComponentHashUpdate.ReadsPartRanges(match))
			return new LodTarget(hash, null, null);

		var branches = match.Override.PartRefs.Where(r => r.Location == PartLocation.Branch).ToList();
		if (branches.Count > 0)
		{
			var map = new Dictionary<int, (int, int?)>();
			foreach (var partRef in branches)
			{
				var lod0 = match.Component.Source?.Parts.FirstOrDefault(p => p.FirstIndex == partRef.FirstIndex);
				var lodPart = lod0 is null ? null : ComponentHashes.Part(lod, lod0.Class);
				if (lodPart is not null)
					map[partRef.FirstIndex] = (lodPart.FirstIndex, lodPart.IndexCount);
			}

			var complete = match.Ref.Kind == HashKind.Ib || map.Count == branches.Count;
			return complete && map.Count > 0 ? new LodTarget(hash, null, null, map) : null;
		}

		if (match.Override.MatchFirstIndex is not { } first)
			return new LodTarget(hash, null, null);

		var part = match.Component.Source?.Parts.FirstOrDefault(p => p.FirstIndex == first) is { } lod0Part ? ComponentHashes.Part(lod, lod0Part.Class) : null;
		return part is null ? null : new LodTarget(hash, part.FirstIndex, part.IndexCount);
	}

	public string Rewrite(string condition)
	{
		if (Branches is null || PartBranches.FirstIndex(condition) is not { } first || !Branches.TryGetValue(first, out var to))
			return condition;
		return PartBranches.Condition(to.First, to.Count);
	}

	public bool Matches(IniSection section)
	{
		if (!Hash.Equals(section.Setting("hash"), StringComparison.OrdinalIgnoreCase))
			return false;

		if (Branches is null)
			return FirstIndex == section.IntSetting("match_first_index");

		var branches = PartBranches.Branches(section);
		return branches.Count > 0 && branches.All(p => IsOfLevel(p.Ref));
	}

	public bool MatchesPart(IniSection section) =>
		Branches is not null
		&& Hash.Equals(section.Setting("hash"), StringComparison.OrdinalIgnoreCase)
		&& Branches.Values.Any(to => to.First == section.IntSetting("match_first_index"));

	public bool IsCoveredBy(IEnumerable<IniSection> parts) =>
		Branches is not null && Branches.Values.All(to => parts.Any(p => p.IntSetting("match_first_index") == to.First));

	private bool IsOfLevel(PartRef part) =>
		!Branches!.ContainsKey(part.FirstIndex)
		|| Branches.Values.Any(to => to.First == part.FirstIndex && (part.IndexCount is null || part.IndexCount == to.Count));
}
