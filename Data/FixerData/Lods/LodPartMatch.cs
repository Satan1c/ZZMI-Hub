using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Lods;

public sealed record LodPartMatch(string?[] Classes, bool Verified)
{
	public static LodPartMatch Of(
		IReadOnlyList<PartSnapshot> lod0,
		IReadOnlyList<PartSnapshot> lod,
		IReadOnlyDictionary<string, PartBox>? lod0Boxes,
		IReadOnlyDictionary<string, PartBox>? lodBoxes)
	{
		if (lod0.Count == 0 || lod.Count == 0)
			return new LodPartMatch([.. lod.Select(_ => (string?)null)], true);

		if (lod0.Count == 1 && lod.Count == 1)
			return new LodPartMatch([lod0[0].Class], true);

		if (lod0Boxes is not null && lodBoxes is not null && ByGeometry(lod0, lod, lod0Boxes, lodBoxes) is { } classes)
			return new LodPartMatch(classes, true);

		return ByTextures(lod0, lod);
	}

	public void Relabel(ComponentSnapshot component)
	{
		component.Parts = [.. component.Parts.Where((_, i) => Classes[i] is not null)];

		foreach (var (part, partClass) in component.Parts.Zip(Classes.OfType<string>()))
			part.Class = partClass;
	}

	public List<string> Changes(IReadOnlyList<PartSnapshot> parts) =>
		[.. parts.Select((p, i) => Classes[i] switch
		{
			null => $"{p.Class} unresolved",
			var partClass when partClass != p.Class => $"{p.Class}->{partClass}",
			_ => "",
		}).Where(change => change.Length > 0)];

	private static string?[]? ByGeometry(
		IReadOnlyList<PartSnapshot> lod0,
		IReadOnlyList<PartSnapshot> lod,
		IReadOnlyDictionary<string, PartBox> lod0Boxes,
		IReadOnlyDictionary<string, PartBox> lodBoxes)
	{
		if (LodShapeStages.ByShape(lod0, lod, lod0Boxes, lodBoxes) is not { } classes)
			return null;

		if (classes.Contains(null))
			classes = LodShapeStages.ByAxisFreeShape(lod0, lod, lod0Boxes, lodBoxes, classes);

		classes = ByUniqueTextures(lod0, lod, classes);

		if (lod.Count >= lod0.Count || !classes.Contains(null))
			return classes;

		var distinguishing = DistinguishingTokens(lod0.Where(p => !classes.Contains(p.Class)).Select(TexturesOf));

		return LodShapeStages.ByNearest(
			lod0,
			lod,
			lod0Boxes,
			lodBoxes,
			classes,
			(a, b) => TexturesCompatible(a, b, distinguishing));
	}

	private static LodPartMatch ByTextures(IReadOnlyList<PartSnapshot> lod0, IReadOnlyList<PartSnapshot> lod)
	{
		var sets0 = lod0.Select(TexturesOf).ToList();
		var sets = lod.Select(TexturesOf).ToList();
		var distinguishing = DistinguishingTokens(sets0);

		if (distinguishing.Count == 0 || sets.All(s => s.Count == 0))
			return new LodPartMatch([.. lod.Select(p => lod0.Any(b => b.Class == p.Class) ? p.Class : null)], false);

		if (OrderedPairsMatch(sets0, sets, distinguishing))
			return new LodPartMatch([.. lod0.Select(p => p.Class)], AllDistinguished(sets0, sets, distinguishing));

		return new LodPartMatch(ByUniqueTextures(lod0, lod, new string?[lod.Count]), true);
	}

	private static bool OrderedPairsMatch(List<HashSet<string>> sets0, List<HashSet<string>> sets, HashSet<string> distinguishing) =>
		sets0.Count == sets.Count
		&& sets0.Zip(sets).All(pair => pair.First.SetEquals(pair.Second) || SharesDistinguishing(pair.First, pair.Second, distinguishing));

	private static string?[] ByUniqueTextures(IReadOnlyList<PartSnapshot> lod0, IReadOnlyList<PartSnapshot> lod, string?[] classes)
	{
		var open0 = lod0.Where(p => !classes.Contains(p.Class)).ToList();
		var sets0 = open0.Select(TexturesOf).ToList();
		var distinguishing = DistinguishingTokens(sets0);
		var sets = lod.Select((p, i) => classes[i] is null ? TexturesOf(p) : new HashSet<string>()).ToList();

		return [.. classes.Select((c, i) => c ?? (UniqueMatch(sets, sets0, i, distinguishing) is { } j ? open0[j].Class : null))];
	}

	private static int? UniqueMatch(List<HashSet<string>> sets, List<HashSet<string>> sets0, int i, HashSet<string> distinguishing)
	{
		var matches = Enumerable.Range(0, sets0.Count).Where(j => SharesDistinguishing(sets0[j], sets[i], distinguishing)).ToList();

		return matches.Count == 1 && sets.Count(s => SharesDistinguishing(s, sets0[matches[0]], distinguishing)) == 1 ? matches[0] : null;
	}

	private static bool TexturesCompatible(PartSnapshot a, PartSnapshot b, HashSet<string> distinguishing)
	{
		HashSet<string> x = TexturesOf(a), y = TexturesOf(b);
		return x.Count == 0 || y.Count == 0 || distinguishing.Count == 0 || SharesDistinguishing(x, y, distinguishing);
	}

	private static HashSet<string> DistinguishingTokens(IEnumerable<HashSet<string>> sets0) =>
		[.. sets0.SelectMany(s => s).GroupBy(t => t).Where(g => g.Count() == 1).Select(g => g.Key)];

	private static bool AllDistinguished(List<HashSet<string>> sets0, List<HashSet<string>> sets, HashSet<string> distinguishing) =>
		sets0.Zip(sets).All(pair => SharesDistinguishing(pair.First, pair.Second, distinguishing));

	private static bool SharesDistinguishing(HashSet<string> a, HashSet<string> b, HashSet<string> distinguishing) =>
		a.Any(t => distinguishing.Contains(t) && b.Contains(t));

	private static HashSet<string> TexturesOf(PartSnapshot part) => [.. part.Textures.Select(t => $"{t.Slot}={t.Hash}")];
}
