using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Tests.Settings.Tokens;

[Trait("Area", "Settings")]
public sealed class TokenChoiceTests
{
	[Theory]
	[InlineData(" pasted ", "gh", "github", "pasted", GitHubTokenSource.Pasted)]
	[InlineData("  ", " gh ", "github", "gh", GitHubTokenSource.GhToken)]
	[InlineData(null, "", "github", "github", GitHubTokenSource.GitHubToken)]
	[InlineData(null, null, null, null, GitHubTokenSource.None)]
	public void A_pasted_token_comes_first_and_then_the_variables_as_in_gh(
		string? pasted, string? gh, string? github, string? token, GitHubTokenSource source)
	{
		Assert.Equal(token, GitHubToken.ForRequests(pasted, Variables(gh, github)));
		Assert.Equal(source, GitHubToken.SourceOf(pasted, Variables(gh, github)));
	}

	[Theory]
	[InlineData("a b")]
	[InlineData("a\nb")]
	[InlineData("tökén")]
	public void Text_that_cannot_be_a_token_is_never_sent(string text) =>
		Assert.Null(GitHubToken.ForRequests(text, Variables(null, null)));

	[Fact]
	public void A_whole_pasted_file_is_never_sent() =>
		Assert.Null(GitHubToken.ForRequests(new string('a', 5000), Variables(null, null)));

	private static Func<string, string?> Variables(string? gh, string? github) => name => name switch
	{
		"GH_TOKEN" => gh,
		"GITHUB_TOKEN" => github,
		_ => null,
	};
}
