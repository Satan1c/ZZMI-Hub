using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.Shared.Identification.Matching;

public sealed record ComponentMatch(CharacterHistory Character, string Component, int Version)
{
	public CharacterVersion At => Character.Versions[Version];

	public ComponentSnapshot? Source => FixerIndex.Component(At, Component);

	public string Owner => $"{Character.Name}/{Component}";

	public bool IsLatest => Version == Character.Latest().Index;

	public override string ToString() => $"{Owner} (v{Version}, {At.Date:yyyy-MM-dd})";
}

public sealed record OverrideMatch(OverrideInfo Override, HashRef Ref, ComponentMatch Component);

public sealed class ModFingerprint
{
	private ModFingerprint(List<OverrideMatch> matches, List<LodMatch> lods, IReadOnlyList<string> mixed)
	{
		Overrides = matches;
		Components = matches.Select(m => m.Component).Distinct().ToList();
		LodComponents = lods;
		MixedCharacters = mixed;
	}

	public IReadOnlyList<OverrideMatch> Overrides { get; }

	public IReadOnlyList<ComponentMatch> Components { get; }

	public IReadOnlyList<LodMatch> LodComponents { get; }

	public IReadOnlyList<string> MixedCharacters { get; }

	public IEnumerable<OverrideMatch> For(ComponentMatch component) => Overrides.Where(o => o.Component == component);

	public static ModFingerprint Of(ModContext mod, FixerIndex index)
	{
		var hashed = mod.Analysis.Overrides
			.Where(o => o.Hash is not null)
			.Select(o => (Override: o, Refs: index.Find(o.Hash!)))
			.ToList();

		var credited = CreditMeshes(hashed, IniScores.Deciding(mod, index));

		var meshes = credited
			.Select(x => (x.Override, Refs: x.Refs.BaseOnly()))
			.Where(x => x.Refs.Count > 0)
			.ToList();

		var votes = OwnerVotes(meshes);
		var owned = meshes
			.Select(x => (x.Override, Refs: OwnedBy(x.Refs, votes)))
			.ToList();

		var components = ComponentsOf(owned);
		var matches = CreditOverrides(WithoutLods(hashed), owned, components, votes);
		if (matches.Count == 0)
			UnknownMeshHashes.ReportOnce(mod, index);

		return new ModFingerprint(matches, LodMatch.Of(credited), Mixed(IniScores.Own(mod, index)));
	}

	private static IReadOnlyList<string> Mixed(CharacterScores own)
	{
		var characters = own.UniqueCharacters;
		return characters.Count >= 2 ? characters : [];
	}

	private static List<(OverrideInfo Override, List<HashRef> Refs)> CreditMeshes(
		List<(OverrideInfo Override, IReadOnlyList<HashRef> Refs)> hashed,
		CharacterScores scores) =>
		hashed
			.Select(x => (x.Override, Refs: scores.Credit(x.Refs.Where(r => r.Kind != HashKind.Texture).ToList())))
			.ToList();

	private static List<(OverrideInfo Override, List<HashRef> Refs)> WithoutLods(List<(OverrideInfo Override, IReadOnlyList<HashRef> Refs)> hashed) =>
		hashed.Select(x => (x.Override, Refs: x.Refs.BaseOnly())).ToList();

	private static Dictionary<string, ComponentMatch> ComponentsOf(List<(OverrideInfo Override, List<HashRef> Refs)> owned) =>
		owned
			.GroupBy(x => x.Refs[0].Owner)
			.ToDictionary(g => g.Key, g => new ComponentMatch(g.First().Refs[0].Character, g.First().Refs[0].Component.Name, PickVersion(g.Select(x => x.Refs))));

	private static List<OverrideMatch> CreditOverrides(
		List<(OverrideInfo Override, List<HashRef> Refs)> hashed,
		List<(OverrideInfo Override, List<HashRef> Refs)> owned,
		Dictionary<string, ComponentMatch> components,
		Dictionary<string, int> votes)
	{
		var ownedMeshes = owned.ToDictionary(x => x.Override, x => x.Refs);

		return hashed
			.Select(x => (x.Override, Refs: ownedMeshes.TryGetValue(x.Override, out var refs) ? refs : OwnedTextures(x.Refs, components, votes)))
			.Where(x => x.Refs.Count > 0)
			.Select(x => new OverrideMatch(x.Override, BestRef(x.Refs, components[x.Refs[0].Owner].Version), components[x.Refs[0].Owner]))
			.ToList();
	}

	internal static List<HashRef> OwnedBy(IReadOnlyList<HashRef> refs, Dictionary<string, int> votes)
	{
		var owner = refs
			.OrderByDescending(c => votes[c.Owner])
			.ThenBy(c => c.Owner, StringComparer.OrdinalIgnoreCase)
			.First().Owner;
		return refs.Where(r => r.Owner == owner).ToList();
	}

	private static List<HashRef> OwnedTextures(IReadOnlyList<HashRef> refs, Dictionary<string, ComponentMatch> components, Dictionary<string, int> votes)
	{
		var identified = refs.Where(r => components.ContainsKey(r.Owner)).ToList();
		return identified.Count > 0 ? OwnedBy(identified, votes) : [];
	}

	internal static Dictionary<string, int> OwnerVotes(List<(OverrideInfo Override, List<HashRef> Refs)> meshes) =>
		meshes
			.SelectMany(x => x.Refs.Select(r => (r.Owner, Hash: x.Override.Hash!.ToLowerInvariant())))
			.Distinct()
			.GroupBy(x => x.Owner)
			.ToDictionary(g => g.Key, g => g.Count());

	private static int PickVersion(IEnumerable<List<HashRef>> refsPerOverride)
	{
		var perHash = refsPerOverride.ToList();
		var common = perHash
			.Select(refs => refs.Select(r => r.Version.Index).ToHashSet())
			.Aggregate((a, b) => a.Intersect(b).ToHashSet());

		return common.Count > 0 ? common.Max() : perHash.SelectMany(refs => refs).Max(r => r.Version.Index);
	}

	private static HashRef BestRef(List<HashRef> refs, int version) =>
		refs.FirstOrDefault(r => r.Version.Index == version) ?? refs.MaxBy(r => r.Version.Index)!;
}
