using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Settings.Languages;

[Trait("Area", "Settings")]
public sealed class PluralTests
{
	[Theory]
	[InlineData(0, "0 files stay")]
	[InlineData(1, "1 file stays")]
	[InlineData(2, "2 files stay")]
	public void The_form_follows_the_number(int count, string expected)
	{
		Assert.Equal(expected, Format("{0} {0:file|files} {0:stays|stay}", count));
		Assert.Equal(expected, Format("{0} {0:file|files} {0:stays|stay}", count.ToString()));
	}

	[Theory]
	[InlineData("some")]
	[InlineData("")]
	[InlineData("1.5")]
	[InlineData(null)]
	public void A_value_that_is_not_a_whole_number_has_no_plural(string? value) =>
		Assert.Throws<FormatException>(() => Format("{0:file|files}", value));

	[Theory]
	[InlineData("{0:one|few|many}")]
	[InlineData("{0:one|few|many|other}")]
	public void A_plural_has_exactly_two_forms(string template) =>
		Assert.Throws<FormatException>(() => Format(template, 1));

	private static string Format(string template, object? value) => string.Format(PluralFormat.Instance, template, value);
}
