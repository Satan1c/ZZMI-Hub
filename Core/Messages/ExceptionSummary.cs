using System.Text.RegularExpressions;

namespace ZZMI_Hub.Core.Messages;

internal static partial class ExceptionSummary
{
	private const string HiddenPath = "[path]";

	public static string Of(Exception exception) => $"{exception.GetType()}: {RootedPath().Replace(exception.Message, HiddenPath)}";

	[GeneratedRegex(@"(?:(?<![A-Za-z0-9])[A-Za-z]:|(?<!\w))[\\/](?=\S)(?:.*[\\/])?(?:[^'""\r\n]*(?=['""])|[^\s'""]*)")]
	private static partial Regex RootedPath();
}
