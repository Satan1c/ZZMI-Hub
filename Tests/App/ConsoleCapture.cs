using System.Runtime.CompilerServices;
using System.Text;

namespace ZZMI_Hub.Tests.App;

internal sealed class ConsoleCapture : TextWriter
{
	private static readonly ConsoleCapture Output = new(Console.Out);
	private static readonly ConsoleCapture Errors = new(Console.Error);

	private readonly TextWriter _console;
	private readonly AsyncLocal<StringWriter?> _captured = new();

	private ConsoleCapture(TextWriter console) => _console = console;

	public override Encoding Encoding => _console.Encoding;

	private TextWriter Target => _captured.Value ?? _console;

	[ModuleInitializer]
	internal static void Install()
	{
		Console.SetOut(Output);
		Console.SetError(Errors);
	}

	public static RunOutcome Of(Func<int> command)
	{
		using var output = new StringWriter();
		using var errors = new StringWriter();
		(Output._captured.Value, Errors._captured.Value) = (output, errors);

		try
		{
			return new RunOutcome(command(), output.ToString(), errors.ToString());
		}
		finally
		{
			(Output._captured.Value, Errors._captured.Value) = (null, null);
		}
	}

	public override void Write(char value) => Target.Write(value);

	public override void Write(string? value) => Target.Write(value);

	public override void WriteLine(string? value) => Target.WriteLine(value);
}
