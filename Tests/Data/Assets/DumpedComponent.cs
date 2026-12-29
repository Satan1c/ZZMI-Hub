using System.Text.Json;
using System.Text.Json.Nodes;

namespace ZZMI_Hub.Tests.Data.Assets;

internal sealed record DumpedComponent(string Name, int Seed)
{
	public string Ib => HashOf(1);

	public string Position { get; init; } = Hash(Seed, 2);

	public string Blend { get; init; } = Hash(Seed, 3);

	public string Texcoord { get; init; } = Hash(Seed, 4);

	public string Draw { get; init; } = Hash(Seed, 5);

	public int[] Starts { get; init; } = [0];

	public int[]? Counts { get; init; }

	public string[]? Classes { get; init; }

	public Dictionary<string, string>[]? Textures { get; init; }

	public string? Traits { get; init; }

	public static string HashJson(params DumpedComponent[] components) =>
		$"[{string.Join(",", components.Select(component => component.ToJson()))}]";

	public string ToJson()
	{
		var entry = new JsonObject
		{
			["component_name"] = Name,
			["root_vs"] = "",
			["draw_vb"] = Draw,
			["position_vb"] = Position,
			["blend_vb"] = Blend,
			["texcoord_vb"] = Texcoord,
			["ib"] = Ib,
			["object_indexes"] = JsonSerializer.SerializeToNode(Starts),
		};

		if (Counts is not null)
			entry["object_index_counts"] = JsonSerializer.SerializeToNode(Counts);

		if (Classes is not null)
			entry["object_classifications"] = JsonSerializer.SerializeToNode(Classes);

		if (Textures is not null)
			entry["texture_hashes"] = JsonSerializer.SerializeToNode(Textures.Select(part => part.Select(texture => new[] { texture.Key, ".dds", texture.Value })));

		if (Traits is not null)
			entry["textures"] = JsonNode.Parse(Traits);

		return entry.ToJsonString();
	}

	private string HashOf(int buffer) => Hash(Seed, buffer);

	private static string Hash(int seed, int buffer) => $"{seed:x4}{buffer:x4}";
}
