using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Output;

internal static class Terminal
{
	private const string DebugVariable = "ZZMI_HUB_DEBUG";

	public static void Write(string text, ConsoleColor? color = null)
	{
		if (color is { } c)
			Console.ForegroundColor = c;

		Console.Write(text);
		if (color is not null)
			Console.ResetColor();
	}

	public static void Line(string text = "", ConsoleColor? color = null) => Write(text + Environment.NewLine, color);

	public static void Error(string text) => Line(text, ConsoleColor.Red);

	public static void Warning(string text)
	{
		Console.ForegroundColor = ConsoleColor.Yellow;
		Console.Error.WriteLine(text);
		Console.ResetColor();
	}

	public static void Cause(Exception? failure)
	{
		if (failure is not null && Environment.GetEnvironmentVariable(DebugVariable) == "1")
			Console.Error.WriteLine(failure);
	}

	public static void Causes(IEnumerable<ApiMessage> messages)
	{
		foreach (var message in messages)
			Cause(message.Exception);
	}

	public static string Ask(string prompt, string? fallback = null)
	{
		Write(fallback is null ? $"{prompt}: " : $"{prompt} [{fallback}]: ", ConsoleColor.Cyan);
		var answer = Console.ReadLine()?.Trim().Trim('"');
		return string.IsNullOrEmpty(answer) ? fallback ?? "" : answer;
	}
}
