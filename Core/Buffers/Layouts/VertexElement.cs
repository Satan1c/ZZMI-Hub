using ZZMI_Hub.Core.Buffers.Formats;

namespace ZZMI_Hub.Core.Buffers.Layouts;

public sealed record VertexElement(string Semantic, int SemanticIndex, ElementFormat Format, int Offset)
{
	private const string SingularWeights = "BLENDWEIGHT";
	private const string PluralWeights = "BLENDWEIGHTS";

	public string Key => OwnKey || !IsSingularWeights ? Name : $"{PluralWeights}{SemanticIndex}";

	public bool OwnKey { get; init; }

	public bool IsSingularWeights => Semantic.Equals(SingularWeights, StringComparison.OrdinalIgnoreCase);

	public bool IsPluralWeights => Semantic.Equals(PluralWeights, StringComparison.OrdinalIgnoreCase);

	public string Name => $"{Semantic}{SemanticIndex}";

	public int End => Offset + Format.ByteSize;

	public override string ToString() => $"{Key}:{Format}@{Offset}";
}
