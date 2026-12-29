namespace ZZMI_Hub.Tests.Game;

internal static class MainTextures
{
	public const string NormalMap = "NormalMap";
	public const int NormalRegister = 4;

	private const string Noise = "Noise";
	private const int NoiseRegister = 2;

	public static readonly IReadOnlyDictionary<int, string> Slots = new Dictionary<int, string>
	{
		[3] = "Diffuse", [NormalRegister] = NormalMap, [5] = "LightMap", [6] = "MaterialMap",
	};

	public static int RegisterOf(string slot) => slot == Noise ? NoiseRegister : Slots.Single(s => s.Value == slot).Key;
}
