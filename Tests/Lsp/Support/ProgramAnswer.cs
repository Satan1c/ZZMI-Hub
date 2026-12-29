namespace ZZMI_Hub.Tests.Lsp.Support;

internal sealed record ProgramAnswer(int ExitCode, string Output = "", string Error = "")
{
	public static readonly ProgramAnswer Ok = new(0);
}

internal delegate ProgramAnswer FakeProgram(IReadOnlyList<string> arguments, byte[] input);
