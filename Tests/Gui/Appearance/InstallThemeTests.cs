using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Gui.Appearance;

[Trait("Area", "Gui")]
public sealed class InstallThemeTests : IDisposable
{
	private const string Night = "night";
	private const string Act = "#222222";

	private readonly Look _look = new();

	public void Dispose() => _look.Dispose();

	[Fact]
	public async Task A_theme_from_a_zip_is_installed_and_used()
	{
		await _look.Install(_look.ZipOf(Night, "", ThemeText.Colors(Act)));

		Assert.Equal((Night, Act), (_look.Model.Current!.Id, _look.Act));
		Assert.Contains("The night", _look.Model.Message);
	}

	[Fact]
	public async Task An_installed_overlay_is_listed_and_the_theme_stays()
	{
		var before = _look.Model.Current!.Id;

		await _look.Install(_look.ZipOf("soft", ThemeText.Overlay, ThemeText.Colors(Act)));

		Assert.Equal(before, _look.Model.Current!.Id);
		Assert.Equal(["soft"], _look.Model.Overlays.Select(overlay => overlay.Id));
	}

	[Fact]
	public async Task A_file_that_is_no_theme_is_refused_and_the_theme_stays()
	{
		await _look.Install(_look.FileOf("junk.zip", [1, 2, 3]));

		Assert.StartsWith(Wording.Of(MessageCode.CouldNotInstall, "junk.zip").TrimEnd('.'), _look.Model.Message);
		Assert.Single(_look.Model.Themes);
	}

	[Fact]
	public async Task A_damaged_zip_is_refused_and_leaves_nothing_behind()
	{
		var colors = ThemeText.Colors(Act);
		var damaged = ZipSizes.Claim(Zip.Of(ThemeText.Manifest(Night, "", colors), colors), colors.Name, 5);

		await _look.Install(_look.FileOf("night.zip", damaged));

		Assert.Contains("night.zip", _look.Model.Message);
		Assert.Empty(Directory.EnumerateFileSystemEntries(_look.Themes));
	}

	[Fact]
	public async Task A_file_that_is_gone_is_told()
	{
		await _look.Install(_look.Folder.PathOf("gone.zip"));

		Assert.Contains("gone.zip", _look.Model.Message);
	}

	[Fact]
	public async Task Closing_the_file_dialog_changes_nothing()
	{
		await _look.Model.InstallFileCommand.ExecuteAsync(null);

		Assert.Equal("", _look.Model.Message);
		Assert.Single(_look.Model.Themes);
	}
}
