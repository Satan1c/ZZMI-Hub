namespace ZZMI_Hub.Core.Settings;

public enum GitHubTokenSource
{
	None,
	Pasted,
	GhToken,
	GitHubToken,
}

public static class GitHubToken
{
	public const string GhVariable = "GH_TOKEN";
	public const string GitHubVariable = "GITHUB_TOKEN";

	public static string? Resolve(string? pasted, Func<string, string?>? environment = null) =>
		Pick(pasted, environment ?? Variable).Token;

	public static GitHubTokenSource SourceOf(string? pasted, Func<string, string?>? environment = null) =>
		Pick(pasted, environment ?? Variable).Source;

	public static string? ForRequests(string? pasted, Func<string, string?>? environment = null) =>
		Resolve(pasted, environment) is { } token && IsUsable(token) ? token : null;

	public const int MaxLength = 1024;

	public static bool IsUsable(string token) =>
		token.Length is > 0 and <= MaxLength && token.All(c => c is > ' ' and < '\u007f');

	private static (string? Token, GitHubTokenSource Source) Pick(string? pasted, Func<string, string?> environment)
	{
		if (Trimmed(pasted) is { } own)
			return (own, GitHubTokenSource.Pasted);
		if (Trimmed(environment(GhVariable)) is { } gh)
			return (gh, GitHubTokenSource.GhToken);

		return Trimmed(environment(GitHubVariable)) is { } github
			? (github, GitHubTokenSource.GitHubToken)
			: (null, GitHubTokenSource.None);
	}

	private static string? Trimmed(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

	private static string? Variable(string name) => Environment.GetEnvironmentVariable(name);
}
