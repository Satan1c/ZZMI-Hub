using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Gui.Appearance;

[Trait("Area", "Gui")]
public sealed class ThemeRescanTests : IDisposable
{
	private const string Night = "night";
	private const string Old = "#111111";
	private const string New = "#222222";

	private readonly Look _look = new();

	public void Dispose() => _look.Dispose();

	private void Use(string members = "")
	{
		_look.Folder.Add(Night, members, ThemeText.Colors(Old));
		_look.Settings.Theme = Night;
		_look.Open();
	}

	private IEnumerable<string> Listed() => _look.Model.Themes.Select(theme => theme.Id);

	[Fact]
	public void A_theme_added_or_removed_by_hand_shows()
	{
		_look.Folder.Add(Night);
		_look.Model.Rescan();
		Assert.Contains(Night, Listed());

		Directory.Delete(_look.Folder.PathOf(Night), recursive: true);
		_look.Model.Rescan();
		Assert.DoesNotContain(Night, Listed());
	}

	[Fact]
	public void The_theme_in_use_stays_when_its_folder_goes()
	{
		Use();

		Directory.Delete(_look.Folder.PathOf(Night), recursive: true);
		_look.Model.Rescan();
		_look.Model.Remember(_look.Settings);

		Assert.Equal((Night, Night), (_look.Model.Current!.Id, _look.Settings.Theme));
	}

	[Fact]
	public void A_theme_in_use_that_becomes_unusable_is_used_again_once_it_works()
	{
		Use();
		_look.Folder.Write(Night, ThemeText.Manifest(Night, "\"format\": 9"));
		_look.Model.Rescan();
		Assert.Equal(ThemeManifest.PlainId, _look.Model.Current!.Id);
		_look.Model.Remember(_look.Settings);

		_look.Folder.Add(Night, ThemeText.Colors(New));
		_look.Open();

		Assert.Equal((Night, New), (_look.Model.Current!.Id, _look.Act));
	}

	[Fact]
	public async Task Updating_the_theme_in_use_applies_it_at_once()
	{
		using var repository = new HostedRepository();
		var source = $"\"git\": \"{repository.Url}\"";
		Use(source);
		repository.Commit(ThemeText.Manifest(Night, source, ThemeText.Colors(New)), ThemeText.Colors(New));

		await _look.Model.Updates.CheckCommand.ExecuteAsync(null);
		await _look.Model.Updates.Rows.Single().UpdateCommand.ExecuteAsync(null);

		Assert.Equal((UpdateState.Updated, New), (_look.Model.Updates.Rows.Single().State, _look.Act));
	}

	[Fact]
	public async Task A_theme_source_that_is_no_git_address_is_told_and_not_checked()
	{
		Use("\"git\": \"https://host/night\"");

		await _look.Model.Updates.CheckCommand.ExecuteAsync(null);

		Assert.Contains("https://host/night", _look.Model.Message);
		Assert.Empty(_look.Model.Updates.Rows);
	}
}
