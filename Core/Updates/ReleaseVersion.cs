using System.Text.RegularExpressions;

namespace ZZMI_Hub.Core.Updates;

public static partial class ReleaseVersion
{
	public static bool IsNewer(string tag, string running) =>
		Parse(tag) is { } offered && Parse("v" + running.Split('+')[0]) is { } own && offered > own;

	private static Version? Parse(string tag) => Tag().Match(tag) is { Success: true } match ? Version.Parse(match.Groups[1].Value) : null;

	[GeneratedRegex(@"\Av([0-9]{1,9}\.[0-9]{1,9}\.[0-9]{1,9})\z")]
	private static partial Regex Tag();
}
