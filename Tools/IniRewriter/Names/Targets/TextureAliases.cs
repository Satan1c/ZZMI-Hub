using ZZMI_Hub.Tools.Shared.Identification.Textures;

namespace ZZMI_Hub.Tools.IniRewriter.Names.Targets;

internal static class TextureAliases
{
	private const string DiffuseMap = "DiffuseMap";

	public static string? Canonical(string name) =>
		name.EndsWith(DiffuseMap, StringComparison.OrdinalIgnoreCase) ? name[..^DiffuseMap.Length] + MainSlots.Diffuse : null;
}
