using ZZMI_Hub.Core.Buffers.Conversion;

namespace ZZMI_Hub.Data.Generator.Geometry;

internal sealed class SkinTable
{
	private const string BoneIndices = "BLENDINDICES0";

	private SkinTable(int slots, int[] bones, double[] weights, int[] boneCounts)
	{
		Slots = slots;
		Bones = bones;
		Weights = weights;
		BoneCounts = boneCounts;
	}

	public int Slots { get; }

	public int[] Bones { get; }

	public double[] Weights { get; }

	public int[] BoneCounts { get; }

	public ReadOnlySpan<int> BonesOf(int vertex) => Bones.AsSpan(vertex * Slots, BoneCounts[vertex]);

	public ReadOnlySpan<double> WeightsOf(int vertex) => Weights.AsSpan(vertex * Slots, Slots);

	public static SkinTable Of(List<Vertex> vertices)
	{
		var slots = vertices.Select(Width).Append(1).Max();
		var table = new SkinTable(
			slots, new int[vertices.Count * slots], new double[vertices.Count * slots], new int[vertices.Count]);

		for (var v = 0; v < vertices.Count; v++)
			table.Fill(v, vertices[v]);

		return table;
	}

	private void Fill(int vertex, Vertex source)
	{
		var indices = source.GetValueOrDefault(BoneIndices);
		var offset = vertex * Slots;
		var count = indices?.Length ?? 0;

		for (var i = 0; i < count; i++)
			Bones[offset + i] = (int)indices![i];

		BoneCounts[vertex] = count;
		if (Explicit(source) is { } weights)
			weights.CopyTo(Weights, offset);
		else if (count > 0)
			Weights[offset] = 1.0;
	}

	private static int Width(Vertex vertex) =>
		Math.Max(vertex.GetValueOrDefault(BoneIndices)?.Length ?? 0, Explicit(vertex)?.Length ?? 0);

	private static double[]? Explicit(Vertex vertex) =>
		vertex.TryGetValue("BLENDWEIGHTS0", out var weights) || vertex.TryGetValue("BLENDWEIGHT0", out weights)
			? weights
			: null;
}
