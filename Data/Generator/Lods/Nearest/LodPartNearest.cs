using System.Numerics;

namespace ZZMI_Hub.Data.Generator.Lods.Nearest;

internal sealed class LodPartNearest
{
	private readonly LodNearest _whole;
	private readonly Dictionary<string, LodNearest?> _parts = [];

	public LodPartNearest(LodNearest whole, Vector3[] positions, IReadOnlyList<string?> partOf)
	{
		_whole = whole;

		foreach (var group in Enumerable.Range(0, positions.Length).Where(i => partOf[i] is not null).GroupBy(i => partOf[i]!))
		{
			var members = group.ToArray();
			var part = new LodNearest([.. members.Select(i => positions[i])], members);
			_parts[group.Key] = part.Spacing() > 0 ? part : null;
		}
	}

	public LodNearest For(string? partClass) => partClass is not null && _parts.GetValueOrDefault(partClass) is { } part ? part : _whole;
}
