using Avalonia.Headless;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class SmokeTests : IDisposable
{
	private readonly Hub _hub = new();

	public static TheoryData<string> Themes => [.. AppThemes.Shipped];

	public void Dispose() => _hub.Dispose();

	private static void Draw(AppWindow window, string page, BindingErrors errors)
	{
		Assert.NotNull(window.View.CaptureRenderedFrame());
		Assert.True(errors.Found.Count == 0, $"{page}: {string.Join('\n', errors.Found.Distinct())}");
	}

	private async Task Fill(MainViewModel model)
	{
		_hub.AddMod("Vega");
		model.Path = _hub.Mods;
		await model.ResourcesRefresh;

		await model.RunCommand.ExecuteAsync(null);
		await model.AnalyzeCommand.ExecuteAsync(null);

		model.Analysis!.ShowQuiet = true;
		model.Analysis.Mods[0].IsExpanded = true;
	}

	[Theory]
	[MemberData(nameof(Themes))]
	public Task Every_page_opens_in_every_theme_without_binding_errors(string theme)
	{
		var settings = new HubSettings { Theme = theme, DataPath = _hub.Data, Tools = [.. HubApi.Tools().Tools.Select(tool => tool.Id)], DryRun = true };

		return AppWindow.Open(settings, async window =>
		{
			using var errors = new BindingErrors();
			Assert.Equal(theme, window.Model.Appearance!.Applied.Id);
			Draw(window, "empty", errors);

			await Fill(window.Model);
			Assert.NotNull(window.Model.Report);
			Assert.NotNull(window.Model.Analysis);

			foreach (var page in Enum.GetValues<ReportPage>())
			{
				window.Model.Page = page;
				Draw(window, page.ToString(), errors);
			}

			window.Model.ToggleSettingsCommand.Execute(null);
			Draw(window, "settings", errors);
		});
	}
}
