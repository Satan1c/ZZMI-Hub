using System.Collections.Frozen;
using System.Text.RegularExpressions;
using ZZMI_Hub.Tools.Shared.Identification.Textures;

namespace ZZMI_Hub.Tools.IniRewriter.Names.Targets;

internal static partial class BindingRoles
{
	private static readonly FrozenDictionary<string, string> Buffers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["vb0"] = "Position",
		["vb1"] = "Texcoord",
		["vb2"] = "Blend",
		["ib"] = "IB",
	}.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

	[GeneratedRegex(@"^Resource\\(?:ZZMI|RabbitFX)\\(?<slot>\w+)$", RegexOptions.IgnoreCase)]
	private static partial Regex LibrarySlotRegex();

	public static string? Buffer(string key) => Buffers.GetValueOrDefault(key);

	public static string? Texture(string key)
	{
		if (LibrarySlotRegex().Match(key) is { Success: true } library)
			return library.Groups["slot"].Value;

		return MainSlots.OfRegister(key);
	}
}
