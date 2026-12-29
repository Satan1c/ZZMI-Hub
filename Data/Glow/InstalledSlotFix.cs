using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Data.Glow.Layouts;

namespace ZZMI_Hub.Data.Glow;

internal static class InstalledSlotFix
{
	private const string Namespace = "SlotFix";

	public static IniDocument? Find(LoaderInstall? install) =>
		install?.InNamespace(Namespace).FirstOrDefault(Parser.HasGlowSection);
}
