using System.Text.Json.Serialization;
using ZZMI_Hub.Data.FixerData.Storage;

namespace ZZMI_Hub.Data.FixerData.Model;

public sealed class FixerDatabase
{
	public const int CurrentSchema = 1;

	public int Schema { get; set; } = CurrentSchema;

	public DateTimeOffset Generated { get; set; }

	public string Source { get; set; } = "";

	public List<CharacterHistory> Characters { get; set; } = [];

	public List<string> SharedHashes { get; set; } = [];
}

public sealed class CharacterHistory
{
	public string Name { get; set; } = "";

	public List<CharacterVersion> Versions { get; set; } = [];

	public List<VersionTransition> Transitions { get; set; } = [];

	public List<LodLevel> Lods { get; set; } = [];

	public Dictionary<string, Dictionary<string, TextureTraits>> Textures { get; set; } = [];
}

public sealed class CharacterVersion
{
	public int Index { get; set; }

	[JsonConverter(typeof(VersionDateConverter))]
	public DateOnly Date { get; set; }

	public List<ComponentSnapshot> Components { get; set; } = [];
}
