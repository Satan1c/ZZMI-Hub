using ZZMI_Hub.Core.Buffers.Conversion;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.Shared.Buffers;

public static class BlendIndices
{
	public const string Indices = "BLENDINDICES0";
	public const string Weights = "BLENDWEIGHTS0";

	public static IVertexTransform Remap(this BoneMap bones) => new BoneRemap(bones);

	public static void Remap(this BoneMap bones, Span<double> indices, ReadOnlySpan<double> weights)
	{
		for (var i = 0; i < Math.Min(indices.Length, weights.Length); i++)
		{
			if (weights[i] > 0)
				indices[i] = bones[(int)indices[i]];
		}
	}

	public static bool LeavesUnchanged(this BoneMap bones, byte[] data, VertexLayout layout) =>
		LayoutConverter.LeavesUnchanged(data, layout, bones.Remap());

	private sealed class BoneRemap(BoneMap bones) : IVertexTransform
	{
		public IReadOnlyList<string> Reads { get; } = [Indices, Weights];

		public IReadOnlyList<string> Changes { get; } = [Indices];

		public void Apply(VertexBlock block)
		{
			if (block.Find(Indices) is not { } indices)
				return;

			if (block.Find(Weights) is not { } weights)
			{
				foreach (ref var index in indices.Values)
					index = bones[(int)index];

				return;
			}

			for (var v = 0; v < block.Count; v++)
				bones.Remap(indices.Of(v), weights.Of(v));
		}
	}
}
