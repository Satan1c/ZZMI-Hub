using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class WindowIconTests
{
	[Fact]
	public Task The_main_window_has_an_icon() => AppWindow.Open(new HubSettings(), window => Assert.NotNull(window.View.Icon));
}
