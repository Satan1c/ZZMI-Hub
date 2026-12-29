namespace ZZMI_Hub.Tools.Shared.Identification.Textures;

public static class MainSlots
{
	public const string Diffuse = "Diffuse";
	public const string NormalMap = "NormalMap";
	public const string LightMap = "LightMap";
	public const string MaterialMap = "MaterialMap";
	public static readonly string[] All = [Diffuse, NormalMap, LightMap, MaterialMap];
	private static readonly string[] Registers = ["ps-t3", "ps-t4", "ps-t5", "ps-t6"];

	public static string? OfRegister(string key)
	{
		var at = Array.FindIndex(Registers, r => r.Equals(key, StringComparison.OrdinalIgnoreCase));
		return at < 0 ? null : All[at];
	}
}
