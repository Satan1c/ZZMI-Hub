using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.Shared.Ini;

public static class ZzmiSlotFix
{
	public const string SetTextures = @"CommandList\ZZMI\SetTextures";
	public const string SetTex = @"CommandList\ZZMI\SetTex";
	public const string SkinTexture = "CommandListSkinTexture";

	public static bool IsItself(IniDocument ini) =>
		ini.Namespace is { } ns && (ns.Equals("ZZMI", StringComparison.OrdinalIgnoreCase) || ns.StartsWith("SlotFix", StringComparison.OrdinalIgnoreCase));

	public static bool IsProvided(string name) =>
		name.Equals(SkinTexture, StringComparison.OrdinalIgnoreCase)
		|| name.StartsWith(@"CommandList\ZZMI\", StringComparison.OrdinalIgnoreCase)
		|| name.StartsWith(@"CommandList\RabbitFX\", StringComparison.OrdinalIgnoreCase)
		|| name.StartsWith("BuiltIn", StringComparison.OrdinalIgnoreCase);

	public static bool IsSetTextures(IniEntry entry) =>
		entry.Is("run") && entry.ValueCode.Trim() is var target &&
		(target.Equals(SetTextures, StringComparison.OrdinalIgnoreCase) || target.Equals(SetTex, StringComparison.OrdinalIgnoreCase));
}
