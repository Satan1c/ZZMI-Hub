using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Buffers.Layouts;

public sealed class VertexLayout(IReadOnlyList<VertexElement> elements, int? stride = null)
{
	public IReadOnlyList<VertexElement> Elements { get; } = KeepWeightsApart(elements);

	public int Stride { get; } = stride ?? (elements.Count == 0 ? 0 : elements.Max(e => e.End));

	private static IReadOnlyList<VertexElement> KeepWeightsApart(IReadOnlyList<VertexElement> elements) =>
		[.. elements.Select(e => e.IsSingularWeights && DeclaresPlural(elements, e.SemanticIndex) ? e with { OwnKey = true } : e)];

	private static bool DeclaresPlural(IReadOnlyList<VertexElement> elements, int index) =>
		elements.Any(e => e.IsPluralWeights && e.SemanticIndex == index);

	public static readonly VertexLayout Empty = new([]);

	public static VertexLayout Sequential(IEnumerable<(string Semantic, int Index, ElementFormat Format)> elements)
	{
		var offset = 0;
		var placed = new List<VertexElement>();
		foreach (var (semantic, index, format) in elements)
		{
			placed.Add(new VertexElement(semantic, index, format, offset));
			offset += format.ByteSize;
		}

		return new VertexLayout(placed);
	}

	public VertexElement? Find(string key) =>
		Elements.FirstOrDefault(e => e.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

	public VertexElement? FindLast(string key) =>
		Elements.LastOrDefault(e => e.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

	public int VerticesIn(ReadOnlySpan<byte> data)
	{
		if (Stride == 0 || data.Length % Stride != 0)
			throw new MessageException(MessageCode.NotWholeVertices, data.Length, Stride);

		return data.Length / Stride;
	}

	public bool SameShape(VertexLayout other) =>
		Stride == other.Stride && Elements.Count == other.Elements.Count
		&& Elements.All(e => other.Find(e.Key) is { } match && match.Format == e.Format && match.Offset == e.Offset);

	public VertexLayout ReadAs(IReadOnlyList<ElementOverride> declared, int stride) => Override(declared, stride);

	public bool Fits => Elements.All(e => e.Offset >= 0 && e.End <= Stride);

	public VertexLayout Override(IReadOnlyList<ElementOverride> overrides, int stride)
	{
		var elements = Elements.ToList();
		for (var i = 0; i < elements.Count; i++)
		{
			var original = elements[i];
			var matching = overrides.Where(o => Targets(o, original)).ToList();
			if (matching.Count == 0)
				continue;

			elements[i] = original with
			{
				Format = matching.LastOrDefault(o => o.Format is not null)?.Format ?? original.Format,
				Offset = matching.LastOrDefault(o => o.Offset is not null)?.Offset ?? original.Offset,
			};

			var delta = elements[i].Format.ByteSize - original.Format.ByteSize;
			if (delta != 0)
				ShiftBehind(elements, i, original.End, delta);
		}

		return new VertexLayout(elements, stride);
	}

	private static bool Targets(ElementOverride declared, VertexElement element) =>
		declared.Key.Equals(element.Key, StringComparison.OrdinalIgnoreCase) || declared.Key.Equals(element.Name, StringComparison.OrdinalIgnoreCase);

	private static void ShiftBehind(List<VertexElement> elements, int changed, int boundary, int delta)
	{
		for (var j = 0; j < elements.Count; j++)
		{
			if (j != changed && elements[j].Offset >= boundary)
				elements[j] = elements[j] with { Offset = elements[j].Offset + delta };
		}
	}

	public override string ToString() => $"stride {Stride}: " + string.Join(", ", Elements.Select(e => $"{e.Key}:{e.Format}"));
}
