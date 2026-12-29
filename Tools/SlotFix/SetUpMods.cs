using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix;

internal static class SetUpMods
{
	private static readonly string[] Markers =
	[
		TextureFamily.Zzmi.Prefix,
		TextureLines.SetTextures,
		@"$\SlotFix\",
		TextureFamily.RabbitFx.Prefix,
		@"CommandList\RabbitFX\",
	];

	public static bool IsSetUp(ModContext mod) =>
		IsSetUp(mod.Ini) || ModCommandLists.Siblings(mod).Any(IsSetUp);

	public static bool IsSetUp(IniDocument ini) =>
		!ZzmiSlotFix.IsItself(ini) && ini.Walk().Any(scoped => IsMarked(scoped.Entry));

	private static bool IsMarked(IniEntry entry) =>
		Mentions(entry.Key) || (entry.Value is { } value && Mentions(value));

	private static bool Mentions(string text) => Markers.Any(marker => text.Contains(marker, StringComparison.OrdinalIgnoreCase));
}
