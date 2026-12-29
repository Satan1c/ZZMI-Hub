using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Ini.Skips;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.ComponentSplitter.Copies;

internal static class OverrideCopies
{
	public static IniSection Buffer(SplitContext split, OverrideMatch match, PlanTarget target, ComponentSnapshot latest, IReadOnlyDictionary<string, string> blends, HashSet<string> claimed)
	{
		var copy = Copy(split, match.Override.Section, target, claimed);
		copy.SetSetting("hash", ComponentHashes.Of(latest, match.Ref) ?? match.Override.Hash!);

		CalledLists.Inline(split.Mod, copy, e => e.Is("vb2") && blends.ContainsKey(ModAnalysis.ResourceName(e.ValueCode)));
		foreach (var entry in copy.Walk().Where("vb2"))
		{
			if (blends.TryGetValue(ModAnalysis.ResourceName(entry.Entry.ValueCode), out var blend))
				entry.Entry.Value = blend;
		}

		return copy;
	}

	public static IniSection? Index(SplitContext split, OverrideMatch match, int targetIndex, PlanTarget target, ComponentSnapshot latest, PartRef? partRef, HashSet<string> claimed)
	{
		if (match.Ref.Kind == HashKind.Blend && latest.Blend is null)
			return null;

		var first = partRef?.FirstIndex ?? match.Override.MatchFirstIndex ?? 0;
		var part = TargetPart(split, target, latest, first);
		if (part is null)
			return null;

		var copy = Copy(split, match.Override.Section, target, claimed);
		copy.SetSetting("hash", match.Ref.Kind == HashKind.Blend ? latest.Blend! : latest.Ib);

		if (partRef is not null)
			TrimToBranch(copy, partRef.FirstIndex, part);
		else
			MoveRange(copy, part);

		CalledLists.Inline(split.Mod, copy, CalledLists.BindsIndices);

		var hadDraws = HasIndexedDraw(copy);
		var kept = CopyDraws.Route(split, copy, targetIndex);
		if (hadDraws && HiddenParts.IsHidden(kept))
			HideOnly(copy, partRef is not null && match.Ref.Kind == HashKind.Ib ? part : null);

		return copy;
	}

	private static void MoveRange(IniSection copy, PartSnapshot part)
	{
		copy.SetSetting("match_first_index", part.FirstIndex.ToString(), after: "hash");
		if (part.IndexCount is { } count)
			copy.SetSetting("match_index_count", count.ToString(), after: "match_first_index");
	}

	private static void TrimToBranch(IniSection copy, int oldFirst, PartSnapshot part)
	{
		foreach (var block in PartBranches.TopLevelChains(copy).ToList())
		{
			var kept = block.Branches.FirstOrDefault(b => PartBranches.FirstIndex(b.Condition) == oldFirst);
			if (kept is null)
				continue;

			var branch = new IniBranch(BranchKind.If, PartBranches.Condition(part.FirstIndex, part.IndexCount));
			branch.Body.AddRange(kept.Body.Select(n => n.Clone()));

			block.Branches.Clear();
			block.Branches.Add(branch);
		}
	}

	private static bool HasIndexedDraw(IniSection copy) =>
		copy.Walk().Any(e => DrawCall.From(e) is { Kind: DrawKind.Indexed or DrawKind.IndexedAuto });

	public static bool IsHideOnly(IniSection copy) =>
		string.Equals(copy.Value("handling"), "skip", StringComparison.OrdinalIgnoreCase)
		&& !copy.Walk().Any(IsIndexed);

	private static void HideOnly(IniSection copy, PartSnapshot? branchPart)
	{
		foreach (var entry in copy.Walk().ToList().Where(IsIndexed))
			entry.Container.Remove(entry.Entry);

		if (branchPart is null || copy.Value("handling") is not null)
			copy.SetSetting("handling", "skip", after: "hash");
		else
			SkipInBranch(copy, branchPart);

		copy.PruneEmptyBlocks();
	}

	private static void SkipInBranch(IniSection copy, PartSnapshot part)
	{
		var skip = new IniEntry("handling", "skip");
		var branch = PartBranches.Branches(copy).FirstOrDefault(b => b.Ref.FirstIndex == part.FirstIndex).Branch;

		if (branch is null)
			IniNodes.AddToEnd(copy.Body, [IniNodes.If(PartBranches.Condition(part.FirstIndex, part.IndexCount), [skip])]);
		else if (!branch.Body.OfType<IniEntry>().Any(ComponentBlend.IsSkip))
			branch.Body.Insert(0, skip);
	}

	private static bool IsIndexed(ScopedEntry entry) =>
		IsIndexBuffer(entry) || DrawCall.From(entry) is { Kind: DrawKind.Indexed or DrawKind.IndexedAuto };

	private static bool IsIndexBuffer(ScopedEntry entry) => entry.Entry.Key.Equals("ib", StringComparison.OrdinalIgnoreCase);

	private static PartSnapshot? TargetPart(SplitContext split, PlanTarget target, ComponentSnapshot latest, int first)
	{
		var oldPart = split.Plan.From?.Parts.FirstOrDefault(p => p.FirstIndex == first);
		var flows = target.SplitTarget?.Parts.Where(f => oldPart is null || f.From == oldPart.Class).ToList() ?? [];

		var partClass = flows.Count > 0 ? flows.MaxBy(f => f.Vertices)!.To : oldPart?.Class ?? "A";
		return latest.Parts.FirstOrDefault(p => p.Class == partClass) ?? latest.Parts.FirstOrDefault();
	}

	public static bool FlowsTo(SplitContext split, PlanTarget target, int first)
	{
		var oldPart = split.Plan.From?.Parts.FirstOrDefault(p => p.FirstIndex == first);
		if (oldPart is null)
			return true;

		var flows = target.SplitTarget?.Parts ?? [];
		return flows.Count == 0 || flows.Any(f => f.From == oldPart.Class);
	}

	private static IniSection Copy(SplitContext split, IniSection original, PlanTarget target, HashSet<string> claimed)
	{
		var ini = split.Mod.Ini;
		var name = Naming.Unique(
			Naming.ForTarget(original.Name, split.OldName, target.Name),
			n => claimed.Contains(n) || (n != original.Name && ini.Find(n) is not null));
		claimed.Add(name);
		return original.Clone(name);
	}
}
