using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Themes;

[Trait("Area", "Themes")]
public sealed class ThemeValuesTests : IDisposable
{
	private const string Night = "night";

	private readonly ThemeFolder _folder = new();

	public void Dispose() => _folder.Dispose();

	private Theme With(string module, string json) => _folder.Add(Night, ($"{module}.json", json))[Night];

	[Fact]
	public void A_theme_changes_only_the_values_it_writes()
	{
		var theme = With("colors", """{ "act": "#2EE6F0", "ink": "#80112233" }""");

		Assert.Equal("#2EE6F0", theme.Text("colors.act"));
		Assert.Equal("#80112233", theme.Text("colors.ink"));
		Assert.Equal(Theme.Plain.Text("colors.text"), theme.Text("colors.text"));
		Assert.Empty(theme.Problems);
	}

	[Theory]
	[InlineData("colors", "act", "\"red\"")]
	[InlineData("colors", "act", "\"#12345\"")]
	[InlineData("colors", "act", "null")]
	[InlineData("shape", "radius", "\"8\"")]
	[InlineData("shape", "pills", "\"true\"")]
	[InlineData("shape", "pills", "null")]
	[InlineData("textures", "panel", "\"missing.png\"")]
	[InlineData("fonts", "element.tool.role", "\"poster\"")]
	public void A_value_that_does_not_fit_is_left_out_and_named(string module, string name, string value)
	{
		var theme = With(module, $$"""{ "{{name}}": {{value}} }""");

		Assert.Equal(Message.Of(MessageCode.ThemeValueInvalid, module, name, value), Assert.Single(theme.Problems));
		Assert.Equal(Theme.Plain.Text($"{module}.{name}"), theme.Text($"{module}.{name}"));
	}

	[Fact]
	public void A_value_the_app_does_not_know_is_named_and_the_rest_are_used()
	{
		var theme = With("colors", """{ "glitter": "#112233", "act": "#2EE6F0" }""");

		Assert.Equal(Message.Of(MessageCode.ThemeValueUnknown, "colors", "glitter"), Assert.Single(theme.Problems));
		Assert.Equal("#2EE6F0", theme.Text("colors.act"));
	}

	[Theory]
	[InlineData(-5, 0)]
	[InlineData(400, 40)]
	[InlineData(12.5, 12.5)]
	public void A_number_is_kept_within_what_the_app_can_show(double written, double used) =>
		Assert.Equal(used, With("shape", FormattableString.Invariant($$"""{ "radius": {{written}} }""")).Number("shape.radius"));

	[Theory]
	[InlineData("\"sounds\": \"sounds.json\"", MessageCode.NotValid)]
	[InlineData("\"shape\": \"gone.json\"", MessageCode.PathMissing)]
	[InlineData("\"shape\": \"broken.json\"", MessageCode.NotValid)]
	public void A_module_that_cannot_be_read_is_named_and_the_others_are_used(string module, MessageCode problem)
	{
		_folder.Add(Night, $$""" "modules": { "colors": "colors.json", {{module}} } """, ThemeText.Colors("#2EE6F0"), ("broken.json", "{ nope"));

		var theme = _folder[Night];

		Assert.Equal(problem, Assert.Single(theme.Problems).Code);
		Assert.Equal("#2EE6F0", theme.Text("colors.act"));
	}

	[Fact]
	public void An_element_takes_the_font_of_its_role_with_its_own_changes_on_top()
	{
		var theme = With("fonts", """
			{
				"role.title.family": "Barlow Condensed", "role.title.weight": 800, "role.title.italic": true, "role.title.upper": true,
				"role.title.shift": -1,
				"element.tool.role": "title", "element.tool.upper": false, "element.tool.size": 18,
				"element.badge.family": "Rubik", "element.badge.weight": 900
			}
			""");

		Assert.Equal(new ElementFont("title", "Barlow Condensed", 800, Italic: true, Upper: false, 18, -1), Font(theme, "tool"));
		Assert.Equal(new ElementFont("label", "Rubik", 900, Italic: false, Upper: false, 11, 1), Font(theme, "badge"));
	}

	[Fact]
	public void Null_gives_an_element_the_font_of_its_role_again()
	{
		_folder.Add("base", ("fonts.json", """{ "element.tool.family": "Rubik", "element.tool.weight": 900, "element.tool.upper": true }"""));
		_folder.Add(Night, ThemeText.Extends("base"), ("fonts.json", """{ "element.tool.family": null, "element.tool.weight": null, "element.tool.upper": "" }"""));

		Assert.Equal(Font(Theme.Plain, "tool"), Font(_folder[Night], "tool"));
	}

	private static ElementFont Font(Theme theme, string element) => theme.For(FontElements.All.Single(e => e.Id == element));
}
