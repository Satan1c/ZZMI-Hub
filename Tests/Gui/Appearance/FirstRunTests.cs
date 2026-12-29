using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.Themes.Install;
using ZZMI_Hub.Gui.ViewModels.Appearance;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Gui.Appearance;

[Trait("Area", "Gui")]
public sealed class FirstRunTests : IDisposable
{
	private const string Version = "1.2.3";
	private const string Street = AppearanceViewModel.DefaultThemeId;
	private const string Old = "#111111";
	private const string New = "#222222";

	private readonly Look _look = new();

	public void Dispose() => _look.Dispose();

	private void Release(string act) => _look.Web.Publish(
		_look.Settings.AppRepository, Version, (ThemeDownload.StreetAsset, Zip.Of(ThemeText.Manifest(Street, "", ThemeText.Colors(act)), ThemeText.Colors(act))));

	private void InstallDefault(string act) => _look.Folder.Add(Street, ThemeText.Colors(act));

	[Fact]
	public async Task The_first_start_fetches_the_default_theme_and_uses_it()
	{
		Release(New);

		await _look.Model.Start(Version);

		Assert.Equal((FirstRun.Done, Street, New), (_look.Model.FirstRun, _look.Model.Current!.Id, _look.Act));
		Assert.Equal(Street, _look.Restart().Current!.Id);
	}

	[Fact]
	public async Task A_failed_download_is_told_and_works_when_tried_again()
	{
		Release(New);
		_look.Web.IsDown = true;
		await _look.Model.Start(Version);
		Assert.True(_look.Model.DownloadFailed);
		Assert.NotEmpty(_look.Model.Message);

		_look.Web.IsDown = false;
		await _look.Model.RetryCommand.ExecuteAsync(null);

		Assert.Equal((false, Street), (_look.Model.DownloadFailed, _look.Model.Current!.Id));
	}

	[Fact]
	public async Task After_a_failed_download_the_next_start_tries_again()
	{
		_look.Web.IsDown = true;
		await _look.Model.Start(Version);
		_look.Web.IsDown = false;
		Release(New);

		await _look.Restart().Start(Version);

		Assert.Equal(Street, _look.Model.Current!.Id);
	}

	[Fact]
	public async Task A_theme_picked_after_a_failed_download_is_kept_after_a_restart()
	{
		_look.Web.IsDown = true;
		await _look.Model.Start(Version);

		_look.Model.Themes.Single().ChooseCommand.Execute(null);
		Assert.False(_look.Model.DownloadFailed);

		_look.Web.IsDown = false;
		Release(New);
		await _look.Restart().Start(Version);

		Assert.Equal(ThemeManifest.PlainId, _look.Model.Current!.Id);
	}

	[Fact]
	public async Task An_installed_default_theme_is_used_without_a_connection()
	{
		InstallDefault(Old);
		_look.Web.IsDown = true;

		await _look.Open().Start(Version);

		Assert.Equal((FirstRun.Done, Street, Old), (_look.Model.FirstRun, _look.Model.Current!.Id, _look.Act));
	}

	[Fact]
	public async Task A_default_theme_the_release_has_changed_is_replaced_at_the_start()
	{
		InstallDefault(Old);
		Release(New);
		_look.Settings.Theme = Street;

		await _look.Open().Start(Version);

		Assert.Equal(New, _look.Act);
	}

	[Fact]
	public async Task A_theme_chosen_before_is_kept_and_no_default_is_fetched()
	{
		_look.Folder.Add("night", ThemeText.Colors(Old));
		_look.Settings.Theme = "night";
		Release(New);

		await _look.Open().Start(Version);

		Assert.Equal(Old, _look.Act);
		Assert.DoesNotContain(_look.Model.Themes, theme => theme.Id == Street);
	}

	[Fact]
	public async Task The_plain_theme_is_written_out_to_copy_and_listed_once()
	{
		_look.Settings.Theme = ThemeManifest.PlainId;

		await _look.Open().Start(Version);

		Assert.True(File.Exists(_look.Folder.PathOf(ThemeManifest.PlainId, ThemeManifest.FileName)));
		Assert.Single(_look.Model.Themes, theme => theme.Id == ThemeManifest.PlainId);
	}

	[Fact]
	public async Task A_themes_folder_that_cannot_be_written_leaves_the_built_in_look()
	{
		_look.Settings.Theme = ThemeManifest.PlainId;
		await File.WriteAllTextAsync(_look.Folder.PathOf(ThemeManifest.PlainId), "", TestContext.Current.CancellationToken);

		await _look.Open().Start(Version);

		Assert.Contains(Wording.Of(MessageCode.CouldNotWrite, _look.Folder.PathOf(ThemeManifest.PlainId)).TrimEnd('.'), _look.Model.Message);
		Assert.Equal(ThemeManifest.PlainId, _look.Model.Current!.Id);
	}
}
