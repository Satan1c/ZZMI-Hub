using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Themes;

[Trait("Area", "Themes")]
public sealed class ThemeLayersTests : IDisposable
{
	private const string Base = "base";
	private const string Night = "night";
	private const string Neon = "neon";
	private const string First = "#111111";
	private const string Second = "#222222";
	private const string Third = "#333333";

	private readonly ThemeFolder _folder = new();

	public void Dispose() => _folder.Dispose();

	private static string Act(Theme theme) => theme.Text("colors.act");

	[Fact]
	public void A_theme_starts_from_the_ones_it_extends()
	{
		_folder.Add("root", ("colors.json", $$"""{ "act": "{{First}}", "text": "{{First}}", "ink": "{{First}}" }"""));
		_folder.Add(Base, ThemeText.Extends("root"), ("colors.json", $$"""{ "act": "{{Second}}", "text": "{{Second}}" }"""));
		_folder.Add(Night, ThemeText.Extends(Base), ThemeText.Colors(Third));

		var theme = _folder[Night];

		Assert.Equal((Third, Second, First), (Act(theme), theme.Text("colors.text"), theme.Text("colors.ink")));
	}

	[Fact]
	public void A_theme_extending_plain_needs_no_installed_copy_of_it()
	{
		_folder.Add(Night, ThemeText.Extends("plain"), ThemeText.Colors(First));

		Assert.Equal((true, First), (_folder[Night].IsSupported, Act(_folder[Night])));
	}

	[Fact]
	public void A_parents_textures_and_atlases_still_draw_in_the_theme_built_on_it()
	{
		_folder.Add(
			Base,
			""" "atlases": { "mine": "mine.atlas.json" } """,
			("mine.atlas.json", """{ "image": "mine.png", "regions": { "dots": { "x": 0, "y": 0, "width": 4, "height": 4 } } }"""),
			("mine.png", "png"), ("ground.png", "png"),
			("textures.json", """{ "ground": "ground.png" }"""));
		_folder.Add(Night, ThemeText.Extends(Base), ("textures.json", """{ "panel": "mine:dots" }"""));

		var theme = _folder[Night];

		Assert.Equal(_folder.PathOf(Base, "ground.png"), theme.Texture("textures.ground")!.Image);
		Assert.Equal(_folder.PathOf(Base, "mine.png"), theme.Texture("textures.panel")!.Image);
	}

	[Theory]
	[InlineData("\"extends\": \"gone\"", MessageCode.ThemeParentMissing)]
	[InlineData("\"extends\": \"future\"", MessageCode.ThemeParentFormat)]
	[InlineData("\"extends\": \"glow\"", MessageCode.ThemeIsOverlay)]
	[InlineData("\"extends\": \"night\"", MessageCode.ThemeBuildsOnItself)]
	[InlineData("\"extends\": \"loop\"", MessageCode.ThemeBuildsOnItself)]
	[InlineData("\"kind\": \"skin\"", MessageCode.ThemeKindUnknown)]
	public void A_theme_that_cannot_be_built_says_why_and_shows_the_plain_look(string members, MessageCode reason)
	{
		_folder.Add("future", "\"format\": 9").Add("glow", ThemeText.Overlay).Add("loop", ThemeText.Extends(Night));
		_folder.Add(Night, members, ThemeText.Colors(First));

		var theme = _folder[Night];

		Assert.Equal(reason, theme.Unsupported!.Code);
		Assert.Equal(Act(Theme.Plain), Act(theme));
	}

	[Fact]
	public void An_option_is_on_by_default_or_as_the_user_chose()
	{
		_folder.Add(
			Night, ThemeText.Options(ThemeText.Option("bright", "bright", byDefault: true), ThemeText.Option("dim", "dim")),
			ThemeText.Colors(First), ("bright.json", ThemeText.Act(Second)), ("dim.json", ThemeText.Act(Third)));

		Assert.Equal(Second, Act(_folder[Night]));
		Assert.Equal(Third, Act(_folder.Compose(Night, [], (Night, ["dim"]))));
		Assert.Equal(First, Act(_folder.Compose(Night, [], (Night, []))));
	}

	[Fact]
	public void Options_of_a_parent_can_be_chosen_too()
	{
		_folder.Add(Base, ThemeText.Options(ThemeText.Option("dim", "dim")), ("dim.json", ThemeText.Act(Second)));
		_folder.Add(Night, ThemeText.Extends(Base));

		var theme = _folder.Compose(Night, [], (Base, ["dim"]));

		Assert.Equal(Second, Act(theme));
		Assert.Equal([(Night, 0), (Base, 1)], theme.OptionGroups.Select(group => (group.OwnerId, group.Options.Count)));
	}

	[Fact]
	public void A_themes_own_values_win_over_the_options_of_its_parent()
	{
		_folder.Add(Base, ThemeText.Options(ThemeText.Option("dim", "dim", byDefault: true)), ("dim.json", ThemeText.Act(Second)));
		_folder.Add(Night, ThemeText.Extends(Base), ThemeText.Colors(Third));

		Assert.Equal(Third, Act(_folder[Night]));
	}

	[Theory]
	[InlineData("dim", "dim", MessageCode.ThemeOptionRepeated)]
	[InlineData("dim", "No Good", MessageCode.ThemeIdInvalid)]
	public void An_option_with_an_id_that_cannot_be_used_is_named_and_left_out(string id, string other, MessageCode problem)
	{
		_folder.Add(Night, ThemeText.Options(ThemeText.Option(id, "dim"), ThemeText.Option(other, "dim")), ("dim.json", ThemeText.Act(Second)));

		var theme = _folder[Night];

		Assert.Equal(id, Assert.Single(theme.Options).Id);
		Assert.Equal(problem, Assert.Single(theme.Problems).Code);
	}

	[Fact]
	public void A_problem_of_an_option_names_the_option_once_it_is_on()
	{
		_folder.Add(Night, ThemeText.Options(ThemeText.Option("dim", "gone")));

		var problem = Assert.Single(_folder.Compose(Night, [], (Night, ["dim"])).Problems);

		Assert.Empty(_folder[Night].Problems);
		Assert.Equal(Message.Of(MessageCode.ThemeOptionProblem, Night, "dim").Because(Message.Of(MessageCode.PathMissing, "gone.json")), problem);
	}

	[Fact]
	public void Overlays_go_over_the_theme_in_the_chosen_order()
	{
		_folder.Add(Night, ThemeText.Colors(First));
		_folder.Add("glow", ThemeText.Overlay, ThemeText.Colors(Second)).Add(Neon, ThemeText.Overlay, ThemeText.Colors(Third));

		Assert.Equal(First, Act(_folder.Compose(Night, [])));
		Assert.Equal(Third, Act(_folder.Compose(Night, ["glow", Neon])));
		Assert.Equal(Second, Act(_folder.Compose(Night, [Neon, "glow"])));
	}

	[Fact]
	public void Options_of_an_overlay_go_over_its_own_values()
	{
		_folder.Add(Night, ThemeText.Colors(First));
		_folder.Add(Neon, $"{ThemeText.Overlay}, {ThemeText.Options(ThemeText.Option("dim", "dim"))}", ThemeText.Colors(Second), ("dim.json", ThemeText.Act(Third)));

		Assert.Equal(Third, Act(_folder.Compose(Night, [Neon], (Neon, ["dim"]))));
	}

	[Theory]
	[InlineData("day", "\"name\": \"Day\"", MessageCode.ThemeNotOverlay)]
	[InlineData("glow", "\"kind\": \"overlay\", \"format\": 9", MessageCode.NotValid)]
	public void A_chosen_overlay_that_cannot_be_used_is_named_and_left_out(string id, string members, MessageCode problem)
	{
		_folder.Add(Night, ThemeText.Colors(First)).Add(id, members, ThemeText.Colors(Second));

		var theme = _folder.Compose(Night, [id]);

		Assert.Equal(First, Act(theme));
		Assert.Equal((problem, id), (Assert.Single(theme.Problems).Code, theme.Problems[0].Args[0]));
	}

	[Fact]
	public void An_overlay_removed_from_the_folder_no_longer_counts()
	{
		_folder.Add(Night, ThemeText.Colors(First));

		var theme = _folder.Compose(Night, ["gone"]);

		Assert.Equal(First, Act(theme));
		Assert.Empty(theme.Problems);
	}

	[Fact]
	public void An_overlay_cannot_be_the_whole_look()
	{
		_folder.Add(Neon, ThemeText.Overlay, ThemeText.Colors(First));

		var theme = _folder.Compose(Neon, []);

		Assert.Equal(MessageCode.ThemeIsOverlay, theme.Unsupported!.Code);
		Assert.Equal(Act(Theme.Plain), Act(theme));
	}

	[Fact]
	public void A_problem_of_another_layer_names_that_layer()
	{
		_folder.Add(Base, ("colors.json", """{ "act": "red" }""")).Add(Night, ThemeText.Extends(Base));
		_folder.Add(Neon, $"{ThemeText.Overlay}, {ThemeText.Extends(Base)}");

		var problems = _folder.Compose(Night, [Neon]).Problems;

		Assert.Equal([MessageCode.ThemeLayerProblem, MessageCode.ThemeLayerProblem], problems.Select(problem => problem.Code));
		Assert.Equal([Base, Neon], problems.Select(problem => problem.Args[0]));
		Assert.Equal([MessageCode.ThemeValueInvalid, MessageCode.ThemeOverlayExtends], problems.Select(problem => problem.Cause!.Code));
	}
}
