using Avalonia;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class AppNameTests
{
	[Fact]
	public Task The_application_is_named_ZZMI_Hub() => AppWindow.Open(new HubSettings(), _ => Assert.Equal("ZZMI-Hub", Application.Current?.Name));
}
