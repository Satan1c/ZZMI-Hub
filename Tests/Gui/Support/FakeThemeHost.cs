using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.ViewModels.Appearance;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class FakeThemeHost : IThemeHost
{
	public Theme? Shown { get; private set; }

	public List<string> Revealed { get; } = [];

	public void Apply(Theme theme) => Shown = theme;

	public void Reveal(string path) => Revealed.Add(path);
}
