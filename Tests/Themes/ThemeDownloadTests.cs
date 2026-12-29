using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Gui.Themes.Install;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Themes;

[Trait("Area", "Themes")]
public sealed class ThemeDownloadTests : IDisposable
{
	private const string Repository = "me/hub";
	private const string Version = "1.2.3";
	private const string Asset = "night.zip";
	private const string Night = "night";
	private const string New = "#222222";

	private readonly ThemeFolder _folder = new();
	private readonly FakeGitHub _web = new();

	public void Dispose() => _folder.Dispose();

	private static byte[] Package(string act) =>
		Zip.Of(ThemeText.Manifest(Night, "", ThemeText.Colors(act)), ThemeText.Colors(act));

	private Task<ThemeInstall> Install() =>
		new ThemeDownload(_web.Client).Install(Repository, Version, Asset, _folder.Root, Night, TestContext.Current.CancellationToken);

	[Fact]
	public async Task A_theme_is_installed_from_the_release()
	{
		_web.Publish(Repository, Version, (Asset, Package(New)));

		var result = await Install();

		Assert.Equal((New, false, null), (result.Theme!.Text("colors.act"), result.UpToDate, result.Failure));
	}

	[Fact]
	public async Task An_unchanged_theme_is_not_downloaded_again()
	{
		_web.Publish(Repository, Version, (Asset, Package(New)));
		await Install();

		var again = await Install();

		Assert.Equal((Night, true), (again.Theme!.Id, again.UpToDate));
		Assert.Single(_web.Asked, url => url.EndsWith(Asset, StringComparison.Ordinal));
	}

	[Fact]
	public async Task A_theme_the_release_has_changed_is_replaced()
	{
		_web.Publish(Repository, Version, (Asset, Package("#111111")));
		await Install();
		_web.Publish(Repository, Version, (Asset, Package(New)));

		var result = await Install();

		Assert.False(result.UpToDate);
		Assert.Equal(New, _folder[Night].Text("colors.act"));
	}

	[Fact]
	public async Task A_download_that_differs_from_its_checksum_is_not_installed()
	{
		_web.Publish(Repository, Version, (Asset, Package(New)));
		_web.Serve(FakeGitHub.AssetUrl(Repository, Version, Asset), Package("#111111"));

		var result = await Install();

		Assert.Equal(MessageCode.DataChecksumMismatch, result.Failure!.Cause!.Code);
		Assert.Empty(_folder.Themes);
	}

	[Fact]
	public async Task A_download_that_is_no_theme_says_so()
	{
		_web.Publish(Repository, Version, (Asset, "not a zip"u8.ToArray()));

		var result = await Install();

		Assert.Equal((MessageCode.CouldNotDownload, MessageCode.ThemeNotAZip), (result.Failure!.Code, result.Failure.Cause!.Code));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task Without_a_connection_or_a_release_the_failure_is_told(bool isDown)
	{
		_web.IsDown = isDown;

		var result = await Install();

		Assert.Equal((null, MessageCode.CouldNotDownload), (result.Theme, result.Failure!.Code));
	}

	[Fact]
	public async Task A_theme_its_git_source_keeps_up_to_date_is_not_downloaded_over()
	{
		_web.Publish(Repository, Version, (Asset, Package(New)));
		_folder.Add(Night, "\"git\": \"https://host/night.git\"", (PackUpdater.RecordFile, "abc"));

		var result = await Install();

		Assert.Equal((Night, true), (result.Theme!.Id, result.UpToDate));
		Assert.Empty(_web.Asked);
	}
}
