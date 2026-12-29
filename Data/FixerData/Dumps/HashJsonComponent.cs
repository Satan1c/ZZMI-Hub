using System.Text.Json.Serialization;

namespace ZZMI_Hub.Data.FixerData.Dumps;

internal sealed class HashJsonComponent
{
	[JsonPropertyName("component_name")] public string ComponentName { get; set; } = "";
	[JsonPropertyName("draw_vb")] public string? DrawVb { get; set; }
	[JsonPropertyName("position_vb")] public string? PositionVb { get; set; }
	[JsonPropertyName("blend_vb")] public string? BlendVb { get; set; }
	[JsonPropertyName("texcoord_vb")] public string? TexcoordVb { get; set; }
	[JsonPropertyName("ib")] public string? Ib { get; set; }
	[JsonPropertyName("object_indexes")] public List<int>? ObjectIndexes { get; set; }
	[JsonPropertyName("object_index_counts")] public List<int>? ObjectIndexCounts { get; set; }
	[JsonPropertyName("object_classifications")] public List<string>? ObjectClassifications { get; set; }

	[JsonPropertyName("texture_hashes")] public List<List<List<string?>?>?>? TextureHashes { get; set; }
}

[JsonSerializable(typeof(List<HashJsonComponent>))]
[JsonSerializable(typeof(List<HashJsonTextures>))]
[JsonSerializable(typeof(HashJsonTexture))]
internal sealed partial class HashJsonContext : JsonSerializerContext;
