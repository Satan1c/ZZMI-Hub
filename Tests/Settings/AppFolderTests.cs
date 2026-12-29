using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Settings;

[Trait("Area", "Settings")]
[Collection(OwnHome.Collection)]
public sealed class AppFolderTests
{
	[Theory]
	[InlineData(true, "/xdg", "C:/Users/me/AppData/Local", "C:/Users/me", "C:/Users/me/AppData/Local/ZZMI-Hub")]
	[InlineData(false, "/xdg", "/ignored", "/home/me", "/xdg/zzmi-hub")]
	[InlineData(false, "", "/ignored", "/home/me", "/home/me/.local/share/zzmi-hub")]
	[InlineData(false, null, "/Users/me/Library/Application Support", "/Users/me", "/Users/me/.local/share/zzmi-hub")]
	public void Each_platform_has_one_folder_for_everything(bool windows, string? xdg, string localAppData, string home, string expected) =>
		Assert.Equal(expected, AppFolders.Resolve(windows, xdg, localAppData, home).Replace('\\', '/'));

	[Fact]
	public void A_variable_moves_everything_to_another_folder()
	{
		using var home = new OwnHome();

		Assert.Equal(
			["settings.json", "presets", "themes", "languages", "data", "cache"],
			new[] { AppFolders.Settings, AppFolders.Presets, AppFolders.Themes, AppFolders.Languages, AppFolders.Data, AppFolders.Cache }
				.Select(path => Path.GetRelativePath(home.Path, path)));
	}
}
