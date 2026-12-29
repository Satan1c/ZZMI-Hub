namespace ZZMI_Hub.Output;

internal sealed class ConsoleProgress : IProgress<string>
{
	private readonly Lock _lock = new();

	public void Report(string value)
	{
		lock (_lock)
			Terminal.Line(value, ConsoleColor.DarkGray);
	}
}
