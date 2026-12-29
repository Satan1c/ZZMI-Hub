using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.VisualTree;
using ZZMI_Hub.Gui.Desktop.Views.Shared;
using ZZMI_Hub.Gui.ViewModels.Updates;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class UpdateBarTests : IDisposable
{
	private readonly InstalledApp _app = new();

	public void Dispose() => _app.Dispose();

	private static List<string?> ShownButtons(AppUpdateViewModel model)
	{
		using var errors = new BindingErrors();
		var window = new Window { Width = 900, Height = 200, Content = new UpdateBar { DataContext = model } };
		window.Show();
		Assert.NotNull(window.CaptureRenderedFrame());
		var shown = window.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible).Select(button => button.Content as string).ToList();
		window.Close();

		Assert.Empty(errors.Found);

		return shown;
	}

	[Fact]
	public Task An_update_that_can_be_installed_has_its_button() => HeadlessApp.Run(async () =>
		Assert.Equal(["What's new", "Update", "Later"], ShownButtons(await _app.Offer(new FakeRestartHost()))));

	[Fact]
	public Task An_update_that_cannot_be_installed_leads_to_the_download_page() => HeadlessApp.Run(async () =>
	{
		_app.Publish();
		var model = _app.Open(isReleased: false);
		await model.CheckCommand.ExecuteAsync(null);

		Assert.Equal(["Open download page", "Later"], ShownButtons(model));
	});
}
