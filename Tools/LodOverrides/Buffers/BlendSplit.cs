using ZZMI_Hub.Core.Buffers.Conversion;
using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.LodOverrides.Buffers;

internal sealed class BlendSplit(IReadOnlyDictionary<int, IReadOnlyList<BoneLink>> remap, BoneMap single, long? quantum) : IVertexTransform
{
	private readonly Dictionary<int, Split> _splits = remap.ToDictionary(p => p.Key, p => new Split([.. p.Value], p.Value.Sum(t => t.Share)));

	private readonly List<int> _used = [];
	private readonly List<(int Bone, double Weight)> _spread = [];

	private sealed record Split(BoneLink[] Targets, double Shares);

	public IReadOnlyList<string> Reads { get; } = [BlendIndices.Indices, BlendIndices.Weights];

	public IReadOnlyList<string> Changes => Reads;

	public static long? QuantumOf(ElementFormat format) =>
		format.Type == ComponentType.UNorm ? (1L << format.BitsPerComponent) - 1 : null;

	public void Apply(VertexBlock block)
	{
		if (block.Find(BlendIndices.Indices) is not { } indices || block.Find(BlendIndices.Weights) is not { } weights)
			return;

		for (var v = 0; v < block.Count; v++)
			Apply(indices.Of(v), weights.Of(v));
	}

	private void Apply(Span<double> indices, Span<double> weights)
	{
		var slots = Math.Min(indices.Length, weights.Length);
		FindUsed(weights[..slots]);

		if (!IsSplit(indices))
		{
			single.Remap(indices, weights);
			return;
		}

		var total = 0.0;
		foreach (var slot in _used)
			total += weights[slot];

		Spread(indices, weights);
		Limit(slots);
		Fit(total);
		Write(indices, weights, slots);
	}

	private void FindUsed(ReadOnlySpan<double> weights)
	{
		_used.Clear();
		for (var i = 0; i < weights.Length; i++)
		{
			if (weights[i] > 0)
				_used.Add(i);
		}
	}

	private bool IsSplit(ReadOnlySpan<double> indices)
	{
		foreach (var slot in _used)
		{
			if (_splits.TryGetValue((int)indices[slot], out var split) && split.Targets.Length > 1)
				return true;
		}

		return false;
	}

	private void Spread(ReadOnlySpan<double> indices, ReadOnlySpan<double> weights)
	{
		_spread.Clear();
		foreach (var slot in _used)
		{
			var bone = (int)indices[slot];
			if (!_splits.TryGetValue(bone, out var split))
			{
				Add(bone, weights[slot]);
				continue;
			}

			foreach (var target in split.Targets)
				Add(target.To, weights[slot] * target.Share / split.Shares);
		}
	}

	private void Add(int bone, double weight)
	{
		for (var i = 0; i < _spread.Count; i++)
		{
			if (_spread[i].Bone != bone)
				continue;

			_spread[i] = (bone, _spread[i].Weight + weight);
			return;
		}

		_spread.Add((bone, weight));
	}

	private void Limit(int slots)
	{
		while (_spread.Count > slots)
		{
			var lightest = 0;
			for (var i = 1; i < _spread.Count; i++)
			{
				if (_spread[i].Weight.CompareTo(_spread[lightest].Weight) <= 0)
					lightest = i;
			}

			_spread.RemoveAt(lightest);
		}
	}

	private void Fit(double total)
	{
		var sum = 0.0;
		foreach (var (_, weight) in _spread)
			sum += weight;

		if (quantum is { } whole)
		{
			FitWhole(sum, (long)Math.Round(total * whole), whole);
			return;
		}

		for (var i = 0; i < _spread.Count; i++)
			_spread[i] = (_spread[i].Bone, _spread[i].Weight * total / sum);
	}

	private void FitWhole(double sum, long units, long whole)
	{
		Span<double> given = stackalloc double[_spread.Count];
		Span<double> remainders = stackalloc double[_spread.Count];

		var used = 0.0;
		for (var i = 0; i < _spread.Count; i++)
		{
			var exact = _spread[i].Weight / sum * units;
			given[i] = Math.Floor(exact);
			remainders[i] = exact - given[i];
			used += given[i];
		}

		Raise(given, remainders, (int)(units - (long)used));

		for (var i = 0; i < _spread.Count; i++)
			_spread[i] = (_spread[i].Bone, given[i] / whole);
	}

	private static void Raise(Span<double> given, ReadOnlySpan<double> remainders, int spare)
	{
		Span<bool> raised = stackalloc bool[given.Length];

		for (var n = 0; n < Math.Min(spare, given.Length); n++)
		{
			var largest = -1;
			for (var i = 0; i < given.Length; i++)
			{
				if (!raised[i] && (largest < 0 || remainders[i].CompareTo(remainders[largest]) > 0))
					largest = i;
			}

			raised[largest] = true;
			given[largest]++;
		}
	}

	private void Write(Span<double> indices, Span<double> weights, int slots)
	{
		foreach (var slot in _used)
			weights[slot] = 0;

		AddUnused(slots);
		for (var i = 0; i < _spread.Count; i++)
		{
			indices[_used[i]] = _spread[i].Bone;
			weights[_used[i]] = _spread[i].Weight;
		}
	}

	private void AddUnused(int slots)
	{
		for (var slot = 0; slot < slots; slot++)
		{
			if (!_used.Contains(slot))
				_used.Add(slot);
		}
	}
}
