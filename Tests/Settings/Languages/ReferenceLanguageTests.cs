using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Settings.Languages;

[Trait("Area", "Settings")]
public sealed class ReferenceLanguageTests : IDisposable
{
	private readonly TempFolder _languages = new();

	private string Manifest => Path.Combine(_languages.Path, "en", "manifest.json");

	private string Messages => Path.Combine(_languages.Path, "en", "messages.csv");

	public void Dispose() => _languages.Dispose();

	[Fact]
	public void A_copy_of_it_is_a_language_that_says_the_same()
	{
		Text.Languages.WriteReference(_languages.Path, "1.0.0");

		Directory.Move(Path.Combine(_languages.Path, "en"), Path.Combine(_languages.Path, "copy"));
		var copy = Text.Languages.Load(_languages.Path, "copy");

		Assert.Equal("1.0.0", copy.MadeFor);
		Assert.Empty(copy.Problems);
		Assert.All(Enum.GetValues<MessageCode>(), code => Assert.Equal(Language.English.Template(code), copy.Template(code)));
	}

	[Fact]
	public void Spreadsheets_see_that_the_texts_are_utf_8()
	{
		Text.Languages.WriteReference(_languages.Path, "1.0.0");

		Assert.Equal([0xEF, 0xBB, 0xBF], File.ReadAllBytes(Messages)[..3]);
	}

	[Theory]
	[InlineData("2.0.0", "")]
	[InlineData("1.0.0", "{ broken")]
	public void A_new_version_of_the_app_or_a_broken_manifest_has_it_written_again(string version, string damage)
	{
		Text.Languages.WriteReference(_languages.Path, "1.0.0");
		if (damage.Length > 0)
			File.WriteAllText(Manifest, damage);
		File.WriteAllText(Messages, "edited");

		Text.Languages.WriteReference(_languages.Path, version);

		Assert.Contains(version, File.ReadAllText(Manifest));
		Assert.NotEqual("edited", File.ReadAllText(Messages));
	}

	[Fact]
	public void The_same_version_leaves_it_alone()
	{
		Text.Languages.WriteReference(_languages.Path, "1.0.0");
		File.WriteAllText(Messages, "edited");

		Text.Languages.WriteReference(_languages.Path, "1.0.0");

		Assert.Equal("edited", File.ReadAllText(Messages));
	}
}
