using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Themes;

[Trait("Area", "Themes")]
public sealed class InstalledThemesTests : IDisposable
{
	private const string Good = "good";

	private readonly ThemeFolder _folder = new();

	public void Dispose() => _folder.Dispose();

	[Theory]
	[InlineData("broken", "{ nope", MessageCode.NotValid)]
	[InlineData("empty", "null", MessageCode.NotValid)]
	[InlineData("moved", """{ "format": 1, "id": "other" }""", MessageCode.IdMismatch)]
	[InlineData("Capital", """{ "format": 1, "id": "Capital" }""", MessageCode.ThemeIdInvalid)]
	[InlineData("nameless", """{ "format": 1 }""", MessageCode.ThemeIdInvalid)]
	public void A_damaged_theme_says_why_and_leaves_the_others_usable(string folder, string manifest, MessageCode reason)
	{
		_folder.Add(Good, ThemeText.Colors("#112233")).Write(folder, ("manifest.json", manifest));

		var problem = Assert.Single(_folder.Problems);

		Assert.Equal((MessageCode.NotValid, folder, reason), (problem.Code, problem.Args[0], problem.Cause!.Code));
		Assert.Equal("#112233", Assert.Single(_folder.Themes).Text("colors.act"));
	}

	[Fact]
	public void A_folder_without_a_manifest_is_named()
	{
		_folder.Write("bare", ("colors.json", "{}"));

		Assert.Equal(Message.Of(MessageCode.PathMissing, "manifest.json"), Assert.Single(_folder.Problems).Cause);
	}

	[Theory]
	[InlineData(2, MessageCode.FormatTooNew)]
	[InlineData(0, MessageCode.FormatTooOld)]
	public void A_theme_in_another_format_is_listed_but_not_usable(int format, MessageCode reason)
	{
		_folder.Add("night", $"\"format\": {format}", ThemeText.Colors("#112233"));

		var theme = _folder["night"];

		Assert.Equal((false, reason), (theme.IsSupported, theme.Unsupported!.Code));
		Assert.Empty(_folder.Problems);
	}

	[Fact]
	public void A_manifest_may_hold_comments_and_a_last_comma()
	{
		_folder.Write(
			"night",
			("manifest.json", """
				{
					// Mine.
					"format": 1, "id": "night", "modules": { "colors": "colors.json", },
				}
				"""),
			ThemeText.Colors("#112233"));

		Assert.Equal("#112233", _folder["night"].Text("colors.act"));
	}

	[Fact]
	public void What_an_update_left_behind_is_not_a_theme()
	{
		_folder.Add(Good).Write(".good.replaced", ThemeText.Manifest(Good));

		Assert.Single(_folder.Themes);
		Assert.Empty(_folder.Problems);
	}

	[Fact]
	public void Without_a_themes_folder_there_are_no_themes()
	{
		Directory.Delete(_folder.Root);

		Assert.Empty(_folder.Themes);
		Assert.Empty(_folder.Problems);
	}

	[Theory]
	[InlineData("https://host/night", MessageCode.PackSourceInvalid)]
	[InlineData("ext::sh -c id", MessageCode.PackSourceInvalid)]
	public void A_source_that_is_no_git_address_is_reported_and_not_used(string git, MessageCode problem)
	{
		_folder.Add("night", $"\"git\": \"{git}\"");

		var source = _folder["night"].Source;

		Assert.Equal((null, problem), (source.Url, source.Problem!.Code));
	}
}
