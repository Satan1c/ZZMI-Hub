using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZZMI_Hub.Gui.Themes.Format;

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, RespectNullableAnnotations = true)]
[JsonSerializable(typeof(ThemeManifest))]
[JsonSerializable(typeof(ThemeAtlas))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(Dictionary<string, JsonElement>))]
internal sealed partial class ThemeJson : JsonSerializerContext;
