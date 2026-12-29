using ZZMI_Hub.Gui.Themes.Install;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Themes;

[Trait("Area", "Themes")]
public sealed class BuiltInThemesTests : IDisposable
{
	private const string Street = "street";
	private const string Plain = "plain";

	private readonly ThemeFolder _folder = new();

	public void Dispose() => _folder.Dispose();

	private static Theme Shipped(string id) => InstalledThemes.List(ThemeFolder.Shipped).Themes.Single(theme => theme.Id == id);

	[Theory]
	[InlineData(Street)]
	[InlineData(Plain)]
	public void A_shipped_theme_has_everything_it_names(string id)
	{
		var theme = Shipped(id);

		Assert.True(theme.IsSupported);
		Assert.Empty(theme.Problems);
	}

	[Fact]
	public void Street_brings_its_own_look()
	{
		var theme = Shipped(Street);

		Assert.NotEqual(Theme.Plain.Text("colors.act"), theme.Text("colors.act"));
		Assert.NotNull(theme.Texture("textures.presets"));
		Assert.NotEmpty(theme.FontFiles);
	}

	[Theory]
	[InlineData(Street)]
	[InlineData(Plain)]
	public void Shown_code_has_no_colour_of_an_error(string id)
	{
		var theme = Shipped(id);
		string[] parts = ["codeSection", "codePrefix", "codeKey", "codeValue", "codeReference", "codeVariable", "codeNumber", "codeComment"];

		Assert.DoesNotContain(theme.Text("colors.alert"), parts.Select(part => theme.Text("colors." + part)));
	}

	[Fact]
	public void The_plain_theme_shows_every_value_a_theme_can_set()
	{
		PlainTheme.Refresh(_folder.Root, "1.0.0");
		var copy = _folder[Plain].Manifest.Modules.Keys.ToDictionary(module => module, module => File.ReadAllText(_folder.PathOf(Plain, module + ".json")));

		Assert.Empty(_folder[Plain].Problems);
		Assert.Equal(["colors", "fonts", "metrics", "motion", "shape", "textures"], copy.Keys.Order());
		Assert.Contains("\"codePrefix\"", copy["colors"], StringComparison.Ordinal);
	}

	[Fact]
	public void The_plain_theme_is_written_again_only_for_another_version()
	{
		PlainTheme.Refresh(_folder.Root, "1.0.0");
		File.WriteAllText(_folder.PathOf(Plain, "colors.json"), ThemeText.Act("#111111"));

		PlainTheme.Refresh(_folder.Root, "1.0.0");
		var kept = _folder[Plain].Text("colors.act");
		PlainTheme.Refresh(_folder.Root, "1.1.0");

		Assert.Equal(("#111111", Theme.Plain.Text("colors.act")), (kept, _folder[Plain].Text("colors.act")));
	}

	[Fact]
	public void The_plain_theme_of_the_repository_is_the_one_the_app_writes()
	{
		var folder = Path.Combine(ThemeFolder.Shipped, Plain);
		var files = Directory.EnumerateFiles(folder).ToDictionary(file => Path.GetFileName(file), File.ReadAllText);

		Assert.Equal(PlainTheme.Files(Shipped(Plain).Manifest.Version), files);
	}
}
