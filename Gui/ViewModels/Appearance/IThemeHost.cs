using ZZMI_Hub.Gui.Themes;

namespace ZZMI_Hub.Gui.ViewModels.Appearance;

public interface IThemeHost
{
	void Apply(Theme theme);

	void Reveal(string folder);
}
