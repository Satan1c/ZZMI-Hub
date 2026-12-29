using ZZMI_Hub.Core.Updates;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
public sealed class ReleaseVersionTests
{
	[Theory]
	[InlineData("v1.0.1", "1.0.0")]
	[InlineData("v1.10.0", "1.9.0")]
	[InlineData("v2.0.0", "1.99.99")]
	[InlineData("v1.0.1", "1.0.0+4adb034c")]
	public void A_higher_version_is_an_update(string tag, string running) => Assert.True(ReleaseVersion.IsNewer(tag, running));

	[Theory]
	[InlineData("v1.0.0", "1.0.0")]
	[InlineData("v1.0.0", "1.0.0+4adb034c")]
	[InlineData("v1.9.0", "1.10.0")]
	[InlineData("v0.9.9", "1.0.0")]
	public void The_same_or_a_lower_version_is_no_update(string tag, string running) => Assert.False(ReleaseVersion.IsNewer(tag, running));

	[Theory]
	[InlineData("")]
	[InlineData("latest")]
	[InlineData("1.0.1")]
	[InlineData("v1.1")]
	[InlineData("v1.0.1.2")]
	[InlineData("v1.0.1-beta")]
	[InlineData("v1.0.1\n")]
	[InlineData("v99999999999.0.0")]
	public void A_malformed_tag_is_no_update(string tag) => Assert.False(ReleaseVersion.IsNewer(tag, "1.0.0"));

	[Fact]
	public void A_program_without_a_version_gets_no_update() => Assert.False(ReleaseVersion.IsNewer("v1.0.1", "dev"));
}
