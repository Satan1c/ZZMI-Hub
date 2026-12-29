using ZZMI_Hub.Tools.DhashFilter.Textures;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.DhashFilter.Calls;

internal static class BuiltInRuns
{
	private static readonly string[] BindingLists = [@"CommandList\RabbitFX\", @"CommandList\TTL\"];

	public static bool Has(string name) =>
		ZzmiSlotFix.IsProvided(name)
		|| MayBind(name)
		|| name.StartsWith(@"CommandList\SlotFix", StringComparison.OrdinalIgnoreCase)
		|| name.Equals(TextureKeys.SnapshotRun, StringComparison.OrdinalIgnoreCase)
		|| name.Equals(TextureKeys.RestoreRun, StringComparison.OrdinalIgnoreCase);

	public static bool MayBind(string name) =>
		name.Equals(ZzmiSlotFix.SkinTexture, StringComparison.OrdinalIgnoreCase)
		|| BindingLists.Any(library => name.StartsWith(library, StringComparison.OrdinalIgnoreCase));
}
