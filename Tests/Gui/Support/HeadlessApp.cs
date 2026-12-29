using Avalonia;
using Avalonia.Headless;
using HubApp = ZZMI_Hub.Gui.Desktop.App;

namespace ZZMI_Hub.Tests.Gui.Support;

internal static class HeadlessApp
{
	private static readonly Lazy<HeadlessUnitTestSession> Session = new(() => HeadlessUnitTestSession.StartNew(typeof(HeadlessApp)));

	public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<HubApp>()
		.UseSkia()
		.UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });

	public static Task Run(Func<Task> test) => Session.Value.Dispatch(
		async () =>
		{
			await test();

			return true;
		},
		TestContext.Current.CancellationToken);
}
