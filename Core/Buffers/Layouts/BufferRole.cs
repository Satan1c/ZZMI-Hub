namespace ZZMI_Hub.Core.Buffers.Layouts;

public enum BufferRole
{
	Position,
	Blend,
	Texcoord,
}

public static class BufferRoles
{
	public static BufferRole Of(string semantic) => semantic.ToUpperInvariant() switch
	{
		"POSITION" or "NORMAL" or "TANGENT" => BufferRole.Position,
		"BLENDWEIGHT" or "BLENDWEIGHTS" or "BLENDINDICES" => BufferRole.Blend,
		_ => BufferRole.Texcoord,
	};

	public static IReadOnlyDictionary<BufferRole, VertexLayout> Split(VertexLayout combined) =>
		Enum.GetValues<BufferRole>().ToDictionary(
			role => role,
			role => VertexLayout.Sequential(combined.Elements
				.Where(e => Of(e.Semantic) == role)
				.Select(e => (e.Semantic, e.SemanticIndex, e.Format))));
}
