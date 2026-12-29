using ZZMI_Hub.Core.Buffers.Conversion;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.ComponentSplitter.Routing;

internal sealed class VertexScores
{
	private readonly int _vertices;
	private readonly int _targets;
	private readonly double[] _scores;
	private readonly bool[] _supported;
	private readonly double[] _unscored;

	private VertexScores(int vertices, int targets)
	{
		_vertices = vertices;
		_targets = targets;
		_scores = new double[checked(vertices * targets)];
		_supported = new bool[_scores.Length];
		_unscored = new double[targets];
	}

	public static readonly VertexScores None = new(0, 0);

	private static ReadOnlySpan<double> RigidWeight => [1];

	public static VertexScores From(byte[] data, VertexLayout layout, ComponentPlan plan)
	{
		var scores = new VertexScores(layout.VerticesIn(data), plan.Targets.Count);
		var bones = new BoneShares(plan);
		var block = new VertexBlock(layout, [BlendIndices.Indices, BlendIndices.Weights]);

		foreach (var (first, count) in VertexBlock.Runs(scores._vertices))
		{
			block.Read(data, first, count);
			scores.Fill(first, block, bones);
		}

		return scores;
	}

	private void Fill(int first, VertexBlock block, BoneShares bones)
	{
		_supported.AsSpan(first * _targets, block.Count * _targets).Fill(true);
		if (block.Find(BlendIndices.Indices) is not { } indices)
			return;

		var weights = block.Find(BlendIndices.Weights);
		for (var v = 0; v < block.Count; v++)
			Fill((first + v) * _targets, indices.Of(v), weights is null ? RigidWeight : weights.Of(v), bones);
	}

	private void Fill(int start, ReadOnlySpan<double> indices, ReadOnlySpan<double> weights, BoneShares bones)
	{
		for (var i = 0; i < Math.Min(indices.Length, weights.Length); i++)
		{
			if (!(weights[i] > 0))
				continue;

			for (var t = 0; t < _targets; t++)
			{
				var bone = bones.Of((int)indices[i], t);
				_scores[start + t] += weights[i] * bone.Share;
				_supported[start + t] &= bone.Has;
			}
		}
	}

	public int Triangle(uint a, uint b, uint c)
	{
		if (_vertices == 0 || _targets <= 1)
			return 0;

		var first = Of(a);
		var second = Of(b);
		var third = Of(c);

		var best = 0;
		var bestTotal = first[0] + second[0] + third[0];
		for (var t = 1; t < _targets; t++)
		{
			var total = first[t] + second[t] + third[t];
			if (total > bestTotal)
			{
				best = t;
				bestTotal = total;
			}
		}

		return best;
	}

	public bool Supports(int target, uint a, uint b, uint c) =>
		Supports(target, a) && Supports(target, b) && Supports(target, c);

	private bool Supports(int target, uint vertex) => vertex >= _vertices || _supported[vertex * _targets + target];

	private ReadOnlySpan<double> Of(uint vertex) =>
		vertex >= _vertices ? _unscored : _scores.AsSpan((int)vertex * _targets, _targets);
}
