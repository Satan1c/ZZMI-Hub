using System.Text.RegularExpressions;

namespace ZZMI_Hub.Core.Git;

public static partial class GitAddress
{
	private static readonly HashSet<string> Schemes = ["https", "ssh", "file"];

	public static bool IsValid(string address) =>
		address.EndsWith(".git", StringComparison.OrdinalIgnoreCase)
		&& (address.Contains("://") ? IsUrl(address) : ScpStyle().IsMatch(address));

	private static bool IsUrl(string address) =>
		// On Linux, Uri also accepts a plain path such as /srv/mod.git as a file URL.
		Uri.TryCreate(address, UriKind.Absolute, out var url) && Schemes.Contains(url.Scheme);

	public static string Redact(string text) => Credentials().Replace(text, "$1");

	[GeneratedRegex(@"(://)[^/\s]*@")]
	private static partial Regex Credentials();

	[GeneratedRegex(@"^\w[\w.-]*@[\w.-]+:[^\s:]\S*$")]
	private static partial Regex ScpStyle();
}
