using System.Text.Json.Serialization;
using ZZMI_Hub.Core.Mods.Tools;

namespace ZZMI_Hub.Host.Presets;

public sealed class PresetFile
{
	public string Id { get; set; } = "";

	public string Summary { get; set; } = "";

	public List<string> Chain { get; set; } = [];

	public Dictionary<string, string> Defaults { get; set; } = [];

	public ToolPreset ToPreset() => new(Id, Summary, Chain, Defaults, IsUser: true);

	public static PresetFile From(ToolPreset preset) => new()
	{
		Id = preset.Id,
		Summary = preset.Summary,
		Chain = [.. preset.Chain],
		Defaults = new Dictionary<string, string>(preset.Defaults ?? new Dictionary<string, string>()),
	};
}

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, RespectNullableAnnotations = true)]
[JsonSerializable(typeof(PresetFile))]
internal sealed partial class PresetJson : JsonSerializerContext;
