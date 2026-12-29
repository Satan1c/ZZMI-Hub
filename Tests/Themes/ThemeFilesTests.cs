using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Themes;

[Trait("Area", "Themes")]
public sealed class ThemeFilesTests : IDisposable
{
	private const string Night = "night";
	private const string Atlas = """ "atlases": { "mine": "art/mine.atlas.json" } """;

	private readonly ThemeFolder _folder = new();

	public void Dispose() => _folder.Dispose();

	private Theme WithAtlas(string atlas, string texture = "none") =>
		_folder.Add(Night, Atlas, ("art/mine.atlas.json", atlas), ("art/mine.png", "png"), ("textures.json", $$"""{ "panel": "{{texture}}" }"""))[Night];

	[Fact]
	public void A_texture_is_an_image_file_of_the_theme()
	{
		_folder.Add(Night, ("art/panel.png", "png"), ("textures.json", """{ "panel": "art/panel.png", "ground": "none" }"""));

		var theme = _folder[Night];

		Assert.Equal(new ThemeTexture(_folder.PathOf(Night, "art", "panel.png"), Region: null), theme.Texture("textures.panel"));
		Assert.Null(theme.Texture("textures.ground"));
	}

	[Fact]
	public void A_texture_can_be_a_region_of_an_atlas()
	{
		var theme = WithAtlas("""{ "image": "mine.png", "regions": { "dots": { "x": 1, "y": 2, "width": 3, "height": 4 } } }""", "mine:dots");

		var texture = theme.Texture("textures.panel")!;

		Assert.Empty(theme.Problems);
		Assert.Equal(_folder.PathOf(Night, "art", "mine.png"), texture.Image);
		Assert.Equal((1, 2, 3, 4), (texture.Region!.X, texture.Region.Y, texture.Region.Width, texture.Region.Height));
	}

	[Theory]
	[InlineData("{ nope", MessageCode.NotValid)]
	[InlineData("{}", MessageCode.PathMissing)]
	[InlineData("""{ "image": "gone.png" }""", MessageCode.PathMissing)]
	[InlineData("""{ "image": "mine.png", "regions": { "dots": { "x": 0, "y": 0, "width": 0, "height": 4 } } }""", MessageCode.ThemeRegionNoSize)]
	[InlineData("""{ "image": "mine.png", "regions": { "dots": { "x": -1, "y": 0, "width": 4, "height": 4 } } }""", MessageCode.ThemeRegionNoSize)]
	public void An_atlas_that_cannot_be_used_is_named_and_its_regions_are_left_out(string atlas, MessageCode problem)
	{
		var theme = WithAtlas(atlas, "mine:dots");

		Assert.Equal([problem, MessageCode.ThemeValueInvalid], theme.Problems.Select(p => p.Code));
		Assert.Null(theme.Texture("textures.panel"));
	}

	[Fact]
	public void A_texture_deleted_after_the_theme_was_read_is_left_out()
	{
		_folder.Add(Night, ("panel.png", "png"), ("textures.json", """{ "panel": "panel.png" }"""));
		var theme = _folder[Night];

		File.Delete(_folder.PathOf(Night, "panel.png"));

		Assert.Null(theme.Texture("textures.panel"));
	}

	[Fact]
	public void A_theme_brings_its_fonts_and_names_those_it_lacks()
	{
		_folder.Add(Night, """ "fonts": ["fonts/mine.ttf", "fonts/gone.ttf"] """, ("fonts/mine.ttf", "font"));

		var theme = _folder[Night];

		Assert.Equal([_folder.PathOf(Night, "fonts", "mine.ttf")], theme.FontFiles);
		Assert.Equal(Message.Of(MessageCode.PathMissing, "fonts/gone.ttf"), Assert.Single(theme.Problems));
	}
}
