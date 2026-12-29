using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Themes;

[Trait("Area", "Themes")]
public sealed class HostileThemeTests : IDisposable
{
	private const string Night = "night";

	private readonly ThemeFolder _folder = new();

	public void Dispose() => _folder.Dispose();

	[Fact]
	public void A_theme_that_links_out_of_its_folder_is_refused()
	{
		var outside = Path.Combine(_folder.Outside, "colors.json");
		File.WriteAllText(outside, ThemeText.Act("#112233"));
		_folder.Add(Night).Add("day");

		Link.ToFile(_folder.PathOf(Night, "colors.json"), outside);

		Assert.Equal(Message.Of(MessageCode.PackHasLink, "colors.json"), Assert.Single(_folder.Problems).Cause);
		Assert.Equal("day", Assert.Single(_folder.Themes).Id);
	}

	[Fact]
	public void A_module_outside_the_theme_is_not_read()
	{
		File.WriteAllText(_folder.PathOf("colors.json"), ThemeText.Act("#112233"));
		_folder.Add(Night, """ "modules": { "colors": "../colors.json" } """);

		var theme = _folder[Night];

		Assert.Equal(Message.Of(MessageCode.PathMissing, "../colors.json"), Assert.Single(theme.Problems));
		Assert.Equal(Theme.Plain.Text("colors.act"), theme.Text("colors.act"));
	}

	[Fact]
	public void A_font_or_texture_outside_the_theme_is_not_used()
	{
		File.WriteAllText(_folder.PathOf("outside.png"), "png");
		_folder.Add(Night, """ "fonts": ["../outside.png"] """, ("textures.json", """{ "panel": "../outside.png" }"""));

		var theme = _folder[Night];

		Assert.Empty(theme.FontFiles);
		Assert.Null(theme.Texture("textures.panel"));
		Assert.Equal([MessageCode.ThemeValueInvalid, MessageCode.PathMissing], theme.Problems.Select(problem => problem.Code));
	}
}
