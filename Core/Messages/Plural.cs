namespace ZZMI_Hub.Core.Messages;

public static class Plural
{
	public static string Of(long count, string one, string other) => count == 1 ? one : other;

	public static string Count(long count, string one, string other) => $"{count} {Of(count, one, other)}";
}
