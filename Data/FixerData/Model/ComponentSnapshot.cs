using System.Text.Json.Serialization;

namespace ZZMI_Hub.Data.FixerData.Model;

public sealed class ComponentSnapshot
{
	public string Name { get; set; } = "";

	public string Ib { get; set; } = "";

	public string? Position { get; set; }

	public string? Blend { get; set; }

	public string? Texcoord { get; set; }

	public string? Draw { get; set; }

	public List<PartSnapshot> Parts { get; set; } = [];

	public LayoutSet? Layouts { get; set; }

	public LodRotation? Rotation { get; set; }

	public LodOffset? Offset { get; set; }

	public IReadOnlyDictionary<int, IReadOnlyList<BoneLink>>? BoneRemap { get; set; }

	[JsonIgnore]
	public bool HasGeometry => !string.IsNullOrEmpty(Position);
}

public sealed class PartSnapshot
{
	public string Class { get; set; } = "";

	public bool Classified { get; set; }

	public int FirstIndex { get; set; }

	public int? IndexCount { get; set; }

	public List<TextureSlot> Textures { get; set; } = [];
}

public sealed class TextureSlot
{
	public string Slot { get; set; } = "";

	public string Extension { get; set; } = ".dds";

	public string Hash { get; set; } = "";
}

public sealed class LayoutSet
{
	public List<string> Position { get; set; } = [];

	public List<string> Blend { get; set; } = [];

	public List<string> Texcoord { get; set; } = [];
}
