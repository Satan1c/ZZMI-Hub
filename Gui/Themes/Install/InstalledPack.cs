using ZZMI_Hub.Gui.Themes.Format;

namespace ZZMI_Hub.Gui.Themes.Install;

internal readonly record struct InstalledPack(ThemeManifest Manifest, string Folder);
