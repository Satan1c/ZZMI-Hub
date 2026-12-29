using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.ComponentSplitter.Routing;

namespace ZZMI_Hub.Tools.ComponentSplitter.Copies;

internal static class CopyDraws
{
	private sealed record Variant(IReadOnlyList<BranchScope> Rest, DrawRange? Range);

	public static bool IsIndexed(DrawCall draw) => draw.Kind is DrawKind.Indexed or DrawKind.IndexedAuto;

	public static int Route(SplitContext split, IniSection copy, int targetIndex)
	{
		var kept = 0;
		var bound = new List<ScopedEntry>();

		foreach (var entry in copy.Walk().ToList())
		{
			if (entry.Entry.Is("ib"))
				bound.Add(entry);
			else if (DrawCall.From(entry) is { } draw && IsIndexed(draw))
				kept += Reroute(entry, draw, Variants(split, bound, entry, draw, targetIndex));
		}

		copy.PruneEmptyBlocks();
		return kept;
	}

	private static List<Variant> Variants(SplitContext split, List<ScopedEntry> bound, ScopedEntry entry, DrawCall draw, int targetIndex) =>
		IndexBindings.Reaching(bound, entry)
			.Select(b => new Variant(b.Rest, Range(split, b, draw, targetIndex)))
			.ToList();

	private static DrawRange? Range(SplitContext split, IndexBindings.Bound bound, DrawCall draw, int targetIndex) =>
		split.Routes.For(ModAnalysis.ResourceName(bound.Buffer.Entry.ValueCode), draw).TryGetValue(targetIndex, out var range) ? range : null;

	private static int Reroute(ScopedEntry entry, DrawCall draw, List<Variant> variants)
	{
		var ranges = variants.Select(v => v.Range).Distinct().ToList();
		if (ranges.Count > 1)
			return Guard(entry, draw, variants);

		if (ranges is not [{ } range])
		{
			Detach(entry, draw);
			return 0;
		}

		entry.Entry.Key = KeyNames.DrawIndexed;
		entry.Entry.Value = range.ToString();
		return range.Count;
	}

	private static int Guard(ScopedEntry entry, DrawCall draw, List<Variant> variants)
	{
		var position = Detach(entry, draw);
		entry.Container.InsertRange(position, Guarded(variants, 0));

		return variants.Sum(v => v.Range?.Count ?? 0);
	}

	private static List<IniNode> Guarded(List<Variant> variants, int depth)
	{
		var nodes = new List<IniNode>();
		if (variants.LastOrDefault(v => v.Rest.Count == depth) is { Range: { } range })
			nodes.Add(new IniEntry(KeyNames.DrawIndexed, range.ToString()));

		var deeper = variants.Where(v => v.Rest.Count > depth).GroupBy(v => v.Rest[depth].Block);
		foreach (var block in deeper)
			nodes.Add(Mirror(block.Key, [.. block], depth));

		return nodes;
	}

	private static IniConditional Mirror(IniConditional block, List<Variant> variants, int depth)
	{
		var mirror = new IniConditional();
		foreach (var branch in block.Branches)
		{
			var own = new IniBranch(branch.Kind, branch.Condition);
			own.Body.AddRange(Guarded([.. variants.Where(v => v.Rest[depth].Branch == branch)], depth + 1));
			mirror.Branches.Add(own);
		}

		return mirror;
	}

	private static int Detach(ScopedEntry entry, DrawCall draw)
	{
		var position = entry.Container.IndexOf(entry.Entry);
		if (draw.AnnotatedVertices is not null && position > 0 && entry.Container[position - 1] is IniComment)
			entry.Container.RemoveAt(--position);

		entry.Container.Remove(entry.Entry);
		return position;
	}
}
