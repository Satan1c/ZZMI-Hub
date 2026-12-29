using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.Shared.Identification.Textures;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Textures;

namespace ZZMI_Hub.Tools.SlotFix;

internal sealed partial record SlotTexture(string Slot, string Resource, IniSection? Override, IniEntry? Register, bool Shipped = false)
{
	public const string NormalMap = MainSlots.NormalMap;
	public static readonly string[] Slots = MainSlots.All;

	[GeneratedRegex(@"^ps-t\d+$", RegexOptions.IgnoreCase)]
	private static partial Regex RegisterRegex();

	public static SlotTexture Swapped(TextureFiles files, string slot, string resource, IniSection? section, bool hidden) =>
		new(slot, resource, section, null, slot == NormalMap && !hidden && files.Has(resource));

	public static bool IsRegister(string key) => RegisterRegex().IsMatch(key);

	public static bool GuardsMainTextures(string key) => MainSlots.OfRegister(key) is not null;

	public static bool IsUsable(string? value) => !string.IsNullOrWhiteSpace(value) && !IniNodes.IsNull(value);

	public static string? SlotOf(string slot) => Slots.FirstOrDefault(s => s.Equals(slot, StringComparison.OrdinalIgnoreCase));
}
