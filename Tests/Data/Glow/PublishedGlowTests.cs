using System.Net;
using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Data.Glow.Layouts;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Data.Glow;

[Trait("Area", "Data")]
[Collection(OwnHome.Collection)]
public sealed class PublishedGlowTests : IDisposable
{
	private static readonly string Published = GlowFile.Header + GlowFile.Branch("Nan Body", "GlowMap");
	private static readonly string Other = GlowFile.Header + GlowFile.Branch("Nan Body", "WengineFx");

	private readonly OwnHome _home = new();
	private readonly TempFolder _install = new();
	private readonly FakeWeb _web;
	private Func<HttpResponseMessage> _answer = () => Text(Published);

	public PublishedGlowTests() => _web = new FakeWeb(_ => _answer());

	public static TheoryData<string> Unusable => ["<html>Not found</html>", "[CommandList.Other]\n", Published + new string(' ', 5 * 1024 * 1024)];

	private string Kept => Path.Combine(_home.Path, "cache", "slotfix", "SlotFix.ini");

	public void Dispose()
	{
		_web.Dispose();
		_install.Dispose();
		_home.Dispose();
	}

	[Fact]
	public async Task The_installed_file_is_the_one_with_the_namespace_and_the_section()
	{
		Install("decoy.ini", "namespace = SlotFix\n\n[CommandList.Other]\n");
		Install("stranger.ini", Published.Replace("= SlotFix", "= Stranger"));
		Install("real.ini", Other);

		Assert.Equal("8:WengineFx", await Slots(LoaderInstall.Load(_install.Path)));
		Assert.Empty(_web.Requests);
	}

	[Fact]
	public async Task Without_an_installed_file_it_is_downloaded_once()
	{
		var first = await Slots();
		var second = await Slots();

		Assert.Equal(("8:GlowMap", "8:GlowMap"), (first, second));
		Assert.Equal("raw.githubusercontent.com", Assert.Single(_web.Requests).RequestUri!.Host);
		Assert.Equal([Kept], Directory.EnumerateFiles(_home.Path, "*", SearchOption.AllDirectories));
	}

	[Fact]
	public async Task A_refresh_downloads_it_again()
	{
		Keep(Other);

		Assert.Equal("8:GlowMap", await Slots(refresh: true));
	}

	[Fact]
	public async Task The_kept_copy_stays_when_a_refresh_fails()
	{
		Keep(Other);
		_answer = () => new HttpResponseMessage(HttpStatusCode.InternalServerError);

		Assert.Equal("8:WengineFx", await Slots(refresh: true));
		Assert.Equal(Other, File.ReadAllText(Kept));
	}

	[Fact]
	public async Task A_kept_copy_that_is_damaged_is_downloaded_again()
	{
		Keep("damaged");

		Assert.Equal("8:GlowMap", await Slots());
		Assert.Equal(Published, File.ReadAllText(Kept));
	}

	[Theory]
	[MemberData(nameof(Unusable))]
	public async Task A_download_that_is_something_else_is_not_kept(string body)
	{
		_answer = () => Text(body);

		Assert.Equal("", await Slots());
		Assert.False(File.Exists(Kept));
	}

	[Fact]
	public async Task Without_a_connection_there_is_no_glow()
	{
		_answer = () => throw new HttpRequestException("offline");

		Assert.Equal("", await Slots());
	}

	[Fact]
	public async Task Without_the_folder_of_the_app_nothing_is_downloaded()
	{
		Directory.Delete(_home.Path);

		Assert.Equal("", await Slots());
		Assert.Empty(_web.Requests);
		Assert.False(Directory.Exists(_home.Path));
	}

	[Theory]
	[InlineData("installation-id")]
	[InlineData("installation-id", "installation-id.1a2b3c4d.tmp")]
	[InlineData("installation-id.1a2b3c4d.tmp")]
	[InlineData("mods.lock")]
	[InlineData("mods.lock", "installation-id")]
	public async Task While_the_folder_of_the_app_holds_only_files_of_fixes_nothing_is_downloaded(params string[] files)
	{
		foreach (var file in files)
			File.WriteAllText(Path.Combine(_home.Path, file), "");

		Assert.Equal("", await Slots());
		Assert.Empty(_web.Requests);
	}

	private void Install(string file, string text)
	{
		File.WriteAllText(Path.Combine(_install.Path, file), text);
		File.AppendAllText(Path.Combine(_install.Path, "d3dx.ini"), $"[Include]\ninclude = {file}\n");
	}

	private void Keep(string text)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(Kept)!);
		File.WriteAllText(Kept, text);
	}

	private async Task<string> Slots(LoaderInstall? install = null, bool refresh = false)
	{
		using var client = new HttpClient(_web, disposeHandler: false);
		var glow = await GlowLayoutFiles.Open(install, GlowFile.Assets, refresh, client, TestContext.Current.CancellationToken);

		return glow.Slots("Nan", "Body", "A");
	}

	private static HttpResponseMessage Text(string text) => new(HttpStatusCode.OK) { Content = new StringContent(text) };
}
