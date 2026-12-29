using System.Buffers;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Tools.ComponentSplitter.Routing;

internal readonly record struct DrawRange(int Count, int Start, int BaseVertex)
{
	public int End => Start + Count;

	public bool PartlyOverlaps(DrawRange other) =>
		this != other && Start < other.End && other.Start < End;

	public override string ToString() => $"{Count}, {Start}, {BaseVertex}";
}

internal sealed class DrawRouting
{
	private readonly Dictionary<DrawRange, Dictionary<int, DrawRange>> _routes = [];

	public bool Reordered { get; private set; }

	public Dictionary<int, int> Unsupported { get; } = [];

	public List<Message> Warnings { get; } = [];

	public IReadOnlyDictionary<int, DrawRange> For(DrawRange range) =>
		_routes.TryGetValue(range, out var route) ? route : new Dictionary<int, DrawRange>();

	public void KeepWhole()
	{
		Reordered = false;
		foreach (var (range, route) in _routes.Where(r => r.Value.Count > 1).ToList())
			_routes[range] = new() { [route.MaxBy(r => r.Value.Count).Key] = range };
	}

	public static DrawRouting Route(uint[] indices, IEnumerable<(DrawRange Range, IReadOnlyList<VertexScores> Skins)> draws)
	{
		var routing = new DrawRouting();
		var skins = draws.ToLookup(d => d.Range, d => d.Skins);
		var distinct = skins.Select(g => g.Key).ToList();

		foreach (var range in distinct)
			routing._routes[range] = routing.RouteOf(indices, range, [.. skins[range].SelectMany(s => s).Distinct()], distinct);

		return routing;
	}

	private Dictionary<int, DrawRange> RouteOf(uint[] indices, DrawRange range, List<VertexScores> skins, List<DrawRange> all)
	{
		if (range.Count % 3 != 0 || range.Start < 0 || range.End > indices.Length)
		{
			Warnings.Add(Message.Of(MessageCode.DrawOutsideIndexBuffer, range));
			return new() { [0] = range };
		}

		var ownersBySkin = skins.Select(s => Owners(indices, range, s)).ToList();
		var owners = ownersBySkin[0];
		if (ownersBySkin.Any(other => !other.SequenceEqual(owners)))
			return Whole(range, [.. ownersBySkin.SelectMany(o => o)], MessageCode.DrawSplitsDiffer);

		CountUnsupported(indices, range, owners, skins[0]);
		var counts = CountsOf(owners);

		return counts.Count(c => c > 0) switch
		{
			1 => new() { [owners[0]] = range },
			_ when all.Any(other => other.PartlyOverlaps(range)) => Whole(range, owners, MessageCode.DrawOverlaps),
			_ => Regroup(indices, range, owners, counts),
		};
	}

	private static List<int> Owners(uint[] indices, DrawRange range, VertexScores scores)
	{
		var owners = new List<int>(range.Count / 3);
		for (var i = range.Start; i < range.End; i += 3)
		{
			var b = (uint)range.BaseVertex;
			owners.Add(scores.Triangle(indices[i] + b, indices[i + 1] + b, indices[i + 2] + b));
		}

		return owners;
	}

	private static int[] CountsOf(List<int> owners)
	{
		var counts = new int[owners.Count == 0 ? 0 : owners.Max() + 1];
		foreach (var owner in owners)
			counts[owner]++;

		return counts;
	}

	private void CountUnsupported(uint[] indices, DrawRange range, List<int> owners, VertexScores scores)
	{
		var b = (uint)range.BaseVertex;
		for (var t = 0; t < owners.Count; t++)
		{
			var i = range.Start + t * 3;
			if (!scores.Supports(owners[t], indices[i] + b, indices[i + 1] + b, indices[i + 2] + b))
				Unsupported[owners[t]] = Unsupported.GetValueOrDefault(owners[t]) + 1;
		}
	}

	private Dictionary<int, DrawRange> Whole(DrawRange range, List<int> owners, MessageCode reason)
	{
		var majority = owners.GroupBy(o => o).MaxBy(g => g.Count())!.Key;
		Warnings.Add(Message.Of(reason, range, majority));
		return new() { [majority] = range };
	}

	private Dictionary<int, DrawRange> Regroup(uint[] indices, DrawRange range, List<int> owners, int[] counts)
	{
		var route = new Dictionary<int, DrawRange>();
		var positions = new int[counts.Length];
		var position = range.Start;

		for (var owner = 0; owner < counts.Length; owner++)
		{
			positions[owner] = position;
			position += counts[owner] * 3;

			if (counts[owner] > 0)
				route[owner] = new DrawRange(counts[owner] * 3, positions[owner], range.BaseVertex);
		}

		MoveTriangles(indices.AsSpan(range.Start, range.Count), owners, positions, indices);

		Reordered = true;
		return route;
	}

	private static void MoveTriangles(ReadOnlySpan<uint> triangles, List<int> owners, int[] positions, uint[] indices)
	{
		var rented = ArrayPool<uint>.Shared.Rent(triangles.Length);
		var original = rented.AsSpan(0, triangles.Length);
		triangles.CopyTo(original);

		for (var t = 0; t < owners.Count; t++)
		{
			original.Slice(t * 3, 3).CopyTo(indices.AsSpan(positions[owners[t]]));
			positions[owners[t]] += 3;
		}

		ArrayPool<uint>.Shared.Return(rented);
	}
}
