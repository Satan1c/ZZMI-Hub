using ZZMI_Hub.Gui.Themes.Format;

namespace ZZMI_Hub.Gui.Themes;

public sealed record OptionGroup(string OwnerId, string OwnerName, IReadOnlyList<ThemeOption> Options);
