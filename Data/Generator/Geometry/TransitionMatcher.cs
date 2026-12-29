using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.Generator.Geometry;

internal sealed class TransitionMatcher(GeometryLoader before, GeometryLoader after)
{
	private const double MinimumShare = 0.005;
	private const int MinimumVertices = 8;

	public VersionTransition Match(CharacterVersion versionBefore, CharacterVersion versionAfter)
	{
		var transition = new VersionTransition { From = versionBefore.Index, To = versionAfter.Index };

		var changed = versionBefore.Components.Where(c => c.HasGeometry && !IsUnchanged(c, versionAfter)).ToList();
		if (changed.Count == 0)
			return transition;

		var targets = versionAfter.Components
			.Where(c => !IsUnchanged(c, versionBefore))
			.Select(c => after.Load(versionAfter, c))
			.OfType<ComponentGeometry>()
			.ToList();
		var index = Index(targets);

		foreach (var component in changed)
		{
			var old = before.Load(versionBefore, component);
			var step = old is null ? null : MatchComponent(old, targets, index);
			if (step is not null)
				transition.Components.Add(step);
		}

		return transition;
	}

	private static ComponentTransition? MatchComponent(ComponentGeometry old, List<ComponentGeometry> targets, SpatialIndex index)
	{
		var tally = Tally(old, targets, index);

		var threshold = Math.Max(MinimumVertices, old.Positions.Length * MinimumShare);
		var kept = tally.Counts.Where(c => c.Value >= threshold).OrderByDescending(c => c.Value).ThenBy(c => c.Key, StringComparer.Ordinal).ToList();
		if (kept.Count == 0)
			return null;

		return new ComponentTransition
		{
			From = old.Component,
			Targets = kept.Select(c => Target(c.Key, tally, split: kept.Count > 1)).ToList(),
		};
	}

	private static MatchTally Tally(ComponentGeometry old, List<ComponentGeometry> targets, SpatialIndex index)
	{
		var tally = new MatchTally();
		var near = new List<VertexRef>();
		var unambiguous = UnambiguousCounts(old, targets.Count, index, near);

		for (var i = 0; i < old.Positions.Length; i++)
		{
			index.Near(old.Positions[i], near);
			if (Pick(near, old.Component, targets, unambiguous) is not { } match)
				continue;

			var target = targets[match.Component];
			tally.Counts[target.Component] = tally.Counts.GetValueOrDefault(target.Component) + 1;
			tally.Votes.Add(target.Component, old.Skins, i, target.Skins, match.Vertex);

			if (old.PartOf[i] is { } from && target.PartOf[match.Vertex] is { } to)
				tally.Flows[(target.Component, from, to)] = tally.Flows.GetValueOrDefault((target.Component, from, to)) + 1;
		}

		return tally;
	}

	private static ComponentTarget Target(string component, MatchTally tally, bool split) => new()
	{
		Component = component,
		Bones = split ? tally.Votes.Links(component) : Renumbered(tally.Votes.Links(component)),
		Parts = tally.Flows
			.Where(f => f.Key.Target == component)
			.OrderBy(f => f.Key.From, StringComparer.Ordinal).ThenBy(f => f.Key.To, StringComparer.Ordinal)
			.Select(f => new PartFlow { From = f.Key.From, To = f.Key.To, Vertices = f.Value })
			.ToList(),
	};

	private static Dictionary<int, BoneLink> Renumbered(Dictionary<int, BoneLink> links) =>
		links.Where(link => link.Key != link.Value.To).ToDictionary();

	private static VertexRef? Pick(List<VertexRef> near, string name, List<ComponentGeometry> targets, int[] unambiguous)
	{
		if (near.Count == 0)
			return null;

		foreach (var candidate in near)
		{
			if (targets[candidate.Component].Component.Equals(name, StringComparison.OrdinalIgnoreCase))
				return candidate;
		}

		var best = near[0];
		foreach (var candidate in near)
		{
			if (unambiguous[candidate.Component] > unambiguous[best.Component])
				best = candidate;
		}

		return best;
	}

	private static int[] UnambiguousCounts(ComponentGeometry old, int targets, SpatialIndex index, List<VertexRef> near)
	{
		var counts = new int[targets];

		foreach (var position in old.Positions)
		{
			index.Near(position, near);
			if (near.Count > 0 && InOneComponent(near))
				counts[near[0].Component]++;
		}

		return counts;
	}

	private static bool InOneComponent(List<VertexRef> near)
	{
		foreach (var candidate in near)
		{
			if (candidate.Component != near[0].Component)
				return false;
		}

		return true;
	}

	private static SpatialIndex Index(List<ComponentGeometry> targets)
	{
		var index = new SpatialIndex();
		for (var c = 0; c < targets.Count; c++)
		{
			for (var v = 0; v < targets[c].Positions.Length; v++)
				index.Add(targets[c].Positions[v], new VertexRef(c, v));
		}

		return index;
	}

	private static bool IsUnchanged(ComponentSnapshot component, CharacterVersion other) =>
		other.Components.Any(c =>
			c.Name.Equals(component.Name, StringComparison.OrdinalIgnoreCase) &&
			c.Ib == component.Ib && c.Position == component.Position && c.Blend == component.Blend);

	private sealed class MatchTally
	{
		public BoneVotes Votes { get; } = new();

		public Dictionary<string, int> Counts { get; } = [];

		public Dictionary<(string Target, string From, string To), int> Flows { get; } = [];
	}
}
