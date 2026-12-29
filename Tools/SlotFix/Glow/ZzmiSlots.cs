using ZZMI_Hub.Data.Glow.Checks;

namespace ZZMI_Hub.Tools.SlotFix.Glow;

internal static class ZzmiSlots
{
	public const string EmptyGlowMap = @"Resource\ZZMI\EmptyGlowMap";
	public static readonly string[] Main = SlotTexture.Slots;
	public static readonly string[] Glow = GlowSlots.Names;
	private static readonly string[] All = [.. Main, .. Glow];

	public static string? Named(string name) => All.FirstOrDefault(s => s.Equals(name, StringComparison.OrdinalIgnoreCase));

	public static bool IsGlow(string slot) => Glow.Contains(slot);

	public static int Order(string slot) => Array.IndexOf(All, slot);
}
