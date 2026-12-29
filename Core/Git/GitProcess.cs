using System.ComponentModel;
using System.Diagnostics;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Processes;

namespace ZZMI_Hub.Core.Git;

public static class GitProcess
{
	public const string Program = "git";
	public static readonly TimeSpan NetworkTimeout = TimeSpan.FromMinutes(10);

	internal static readonly string[] RepositoryVariables =
		["GIT_DIR", "GIT_WORK_TREE", "GIT_INDEX_FILE", "GIT_OBJECT_DIRECTORY", "GIT_COMMON_DIR", "GIT_PREFIX"];

	private static readonly TimeSpan DrainTimeout = TimeSpan.FromSeconds(5);

	public static ProcessStartInfo StartInfo(IEnumerable<string> arguments, string? workingDirectory = null)
	{
		var start = ChildProcess.EndWithParent(new ProcessStartInfo(Program) { UseShellExecute = false, RedirectStandardInput = true });
		if (workingDirectory is not null)
			start.WorkingDirectory = workingDirectory;

		foreach (var argument in arguments)
			start.ArgumentList.Add(argument);

		// Git sets these variables for its hooks, and a git started from one would work on that repository.
		foreach (var name in RepositoryVariables)
			start.Environment.Remove(name);

		start.Environment["GIT_TERMINAL_PROMPT"] = "0";
		start.Environment["GCM_INTERACTIVE"] = "never";
		start.Environment["GIT_ASKPASS"] = "";
		start.Environment["SSH_ASKPASS"] = "";

		return start;
	}

	public static (int ExitCode, string Output, string Error) Execute(
		IEnumerable<string> arguments, string? workingDirectory = null, TimeSpan? timeout = null) =>
		Execute(StartInfo(arguments, workingDirectory), timeout);

	public static string Output(
		IReadOnlyList<string> arguments, string? workingDirectory = null, TimeSpan? timeout = null,
		CancellationToken cancel = default)
	{
		var (exitCode, output, error) = Execute(StartInfo(arguments, workingDirectory), timeout, cancel: cancel);

		return exitCode == 0
			? output
			: throw new MessageException(MessageCode.ProcessFailed, Command(arguments), GitAddress.Redact(error.Trim()));
	}

	internal static (int ExitCode, string Output, string Error) Execute(
		ProcessStartInfo start, TimeSpan? timeout, TimeSpan? drain = null, CancellationToken cancel = default)
	{
		start.RedirectStandardOutput = true;
		start.RedirectStandardError = true;
		drain ??= DrainTimeout;

		using var process = Start(start);
		process.StandardInput.Close();
		using var onCancel = cancel.Register(() => ChildProcess.Kill(process));

		var error = ReadToEnd(process.StandardError);
		var output = ReadToEnd(process.StandardOutput);

		if (!process.WaitForExit(timeout ?? Timeout.InfiniteTimeSpan))
		{
			ChildProcess.Kill(process);
			process.WaitForExit(drain.Value);
			throw TimedOut(start, timeout!.Value);
		}

		// A process that git started can keep the pipes open after git exits, so the wait is limited.
		Drain(output, error, drain.Value);
		cancel.ThrowIfCancellationRequested();

		return (process.ExitCode, Collected(output), Collected(error));
	}

	private static void Drain(Task<string> output, Task<string> error, TimeSpan drain)
	{
		// WaitAny, because Task.Wait would wrap a read error in an AggregateException.
		var both = Task.WhenAll(output, error);
		if (Task.WaitAny([both], drain) == 0)
			both.GetAwaiter().GetResult();
	}

	private static Task<string> ReadToEnd(StreamReader reader) =>
		// On a busy thread pool, an async read could finish after the drain time, and the output would be lost.
		Task.Factory.StartNew(reader.ReadToEnd, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

	private static Process Start(ProcessStartInfo start)
	{
		try
		{
			return Process.Start(start) ?? throw new MessageException(MessageCode.CouldNotStart, Program);
		}
		catch (Win32Exception)
		{
			throw new MessageException(MessageCode.CouldNotStart, Program);
		}
	}

	private static string Collected(Task<string> read) => read.IsCompletedSuccessfully ? read.Result : "";

	private static MessageException TimedOut(ProcessStartInfo start, TimeSpan timeout) =>
		new(MessageCode.ProcessTimedOut, Command(start.ArgumentList), timeout.TotalMinutes.ToString("0.##"));

	private static string Command(IEnumerable<string> arguments) =>
		$"{Program} {GitAddress.Redact(string.Join(' ', arguments))}";
}
