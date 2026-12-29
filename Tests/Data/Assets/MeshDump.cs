using System.Globalization;
using System.Text;

namespace ZZMI_Hub.Tests.Data.Assets;

internal sealed record DumpedVertex(float X, float Y, float Z, int[] Bones, float[]? Weights = null);

internal static class MeshDump
{
	private sealed record Element(string Semantic, string Format, int Size, Func<DumpedVertex, IEnumerable<IConvertible>> Values);

	private static readonly Element Position = new("POSITION", "R32G32B32_FLOAT", 12, vertex => [vertex.X, vertex.Y, vertex.Z]);
	private static readonly Element[] Rigid = [Position, new("BLENDINDICES", "R32_UINT", 4, vertex => [vertex.Bones[0]])];

	private static readonly Element[] Skinned =
	[
		Position,
		new("BLENDWEIGHTS", "R32G32B32A32_FLOAT", 16, vertex => Pad(vertex.Weights!)),
		new("BLENDINDICES", "R32G32B32A32_UINT", 16, vertex => Pad(vertex.Bones)),
		new("TEXCOORD", "R32G32_FLOAT", 8, vertex => [vertex.X, vertex.Y]),
	];

	public static string Text(IReadOnlyList<DumpedVertex> vertices)
	{
		var text = new StringBuilder(Header(vertices)).Append("vertex-data:\n\n");

		foreach (var (i, vertex) in vertices.Index())
		{
			foreach (var (element, offset) in Placed(vertices))
				text.Append(CultureInfo.InvariantCulture, $"vb0[{i}]+{offset:000} {element.Semantic}: {string.Join(", ", element.Values(vertex).Select(Number))}\n");
		}

		return text.ToString();
	}

	public static string Header(IReadOnlyList<DumpedVertex> vertices)
	{
		var elements = Placed(vertices).ToList();
		var stride = elements.Sum(placed => placed.Element.Size);
		var text = new StringBuilder($"stride: {stride}\nfirst vertex: 0\nvertex count: {vertices.Count}\ntopology: trianglelist\n");

		foreach (var (i, (element, offset)) in elements.Index())
			text.Append($"element[{i}]:\n  SemanticName: {element.Semantic}\n  SemanticIndex: 0\n  Format: {element.Format}\n  InputSlot: 0\n  AlignedByteOffset: {offset}\n");

		return text.ToString();
	}

	public static byte[] Bytes(IReadOnlyList<DumpedVertex> vertices) =>
	[
		.. vertices.SelectMany(vertex => ElementsOf(vertices).SelectMany(element => element.Values(vertex))).SelectMany(Bytes),
	];

	public static string Draw(int first, int count) =>
		$"byte offset: 0\nfirst index: {first}\nindex count: {count}\ntopology: trianglelist\nformat: DXGI_FORMAT_R16_UINT\n";

	public static string Indices(int first, params int[] indices) =>
		$"{Draw(first, indices.Length)}\n{string.Concat(indices.Chunk(3).Select(triangle => $"{string.Join(' ', triangle)}\n"))}";

	public static byte[] IndexBytes(IEnumerable<int> indices) => [.. indices.SelectMany(index => BitConverter.GetBytes((ushort)index))];

	private static Element[] ElementsOf(IReadOnlyList<DumpedVertex> vertices) => vertices.All(vertex => vertex.Weights is null) ? Rigid : Skinned;

	private static IEnumerable<(Element Element, int Offset)> Placed(IReadOnlyList<DumpedVertex> vertices)
	{
		var offset = 0;

		foreach (var element in ElementsOf(vertices))
		{
			yield return (element, offset);
			offset += element.Size;
		}
	}

	private static IEnumerable<IConvertible> Pad<T>(T[] values) where T : IConvertible => [.. values.Cast<IConvertible>(), .. new T[4 - values.Length].Cast<IConvertible>()];

	private static byte[] Bytes(IConvertible value) => value is float number ? BitConverter.GetBytes(number) : BitConverter.GetBytes((int)value);

	private static string Number(IConvertible value) => value.ToString(CultureInfo.InvariantCulture);
}
