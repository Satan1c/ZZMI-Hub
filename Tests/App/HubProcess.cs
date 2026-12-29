using System.Diagnostics;
using System.Text;
using ZZMI_Hub.Core.Files;

namespace ZZMI_Hub.Tests.App;

internal sealed class HubProcess
{
	private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);

	public string ProgramFolder { get; init; } = AppContext.BaseDirectory;

	public string? Home { get; init; }

	public string? Folder { get; init; }

	public string Input { get; init; } = "";

	public Dictionary<string, string> Variables { get; init; } = [];

	public int? StackKilobytes { get; init; }

	public RunOutcome Run(params string[] arguments)
	{
		using var fresh = new TempFolder();
		using var process = Process.Start(Describe(arguments, Home ?? Path.Combine(fresh.Path, "home")))!;
		var output = process.StandardOutput.ReadToEndAsync();
		var errors = process.StandardError.ReadToEndAsync();

		process.StandardInput.Write(Input);
		process.StandardInput.Close();

		if (!process.WaitForExit(Limit))
		{
			process.Kill(entireProcessTree: true);
			throw new TimeoutException($"'{string.Join(' ', arguments)}' did not end.");
		}

		return new RunOutcome(process.ExitCode, output.GetAwaiter().GetResult(), errors.GetAwaiter().GetResult());
	}

	private ProcessStartInfo Describe(string[] arguments, string home)
	{
		var (program, all) = Command(arguments);
		var start = new ProcessStartInfo(program, all)
		{
			WorkingDirectory = Folder ?? AppContext.BaseDirectory,
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			StandardOutputEncoding = Encoding.UTF8,
			StandardErrorEncoding = Encoding.UTF8,
		};

		foreach (var (name, value) in Variables)
			start.Environment[name] = value;

		start.Environment[AppFolders.HomeVariable] = home;

		return start;
	}

	private (string Program, string[] Arguments) Command(string[] arguments)
	{
		var program = Path.Combine(ProgramFolder, OperatingSystem.IsWindows() ? "ZZMI-Hub.exe" : "ZZMI-Hub");

		return StackKilobytes is null || OperatingSystem.IsWindows()
			? (program, arguments)
			: ("/bin/sh", ["-c", $"ulimit -s {StackKilobytes} && exec \"$0\" \"$@\"", program, .. arguments]);
	}
}
