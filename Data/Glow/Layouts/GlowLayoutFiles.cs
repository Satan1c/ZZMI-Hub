using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Data.Glow.Layouts;

public static class GlowLayoutFiles
{
	public static async Task<IGlowLayoutSource> Open(
		LoaderInstall? install, AssetComponents assets, bool refresh = false, HttpClient? client = null, CancellationToken cancel = default)
	{
		var ini = await Find(install, refresh, client, cancel);

		return ini is null ? GlowLayouts.Empty : Parser.Parse(ini, assets);
	}

	public static async Task<IniDocument?> Find(
		LoaderInstall? install, bool refresh = false, HttpClient? client = null, CancellationToken cancel = default) =>
		InstalledSlotFix.Find(install) ?? await new CachedSlotFix(client ?? CheckedRelease.SharedClient).Get(refresh, cancel);
}
