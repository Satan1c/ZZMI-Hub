using System.ComponentModel;
using System.Diagnostics;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Processes;

namespace ZZMI_Hub.Core.Lsp.Runtime;

internal delegate Task<ProcessResult> ProcessRun(
	string executable, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancel);

internal delegate Task<ProcessResult> ProcessTalk(
	string executable, IReadOnlyList<string> arguments, byte[] input, TimeSpan timeout, CancellationToken cancel);

internal static class ToolProcess
{
	private static readonly TimeSpan ExitAfterKillTimeout = TimeSpan.FromSeconds(5);

	public static Task<ProcessResult> Run(
		string executable, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancel) =>
		Start(executable, arguments, null, timeout, cancel);

	public static Task<ProcessResult> Talk(
		string executable, IReadOnlyList<string> arguments, byte[] input, TimeSpan timeout, CancellationToken cancel) =>
		Start(executable, arguments, input, timeout, cancel);

	private static async Task<ProcessResult> Start(
		string executable, IReadOnlyList<string> arguments, byte[]? input, TimeSpan timeout, CancellationToken cancel)
	{
		var start = ChildProcess.EndWithParent(new ProcessStartInfo(executable)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		});
		foreach (var argument in arguments)
			start.ArgumentList.Add(argument);

		Process? process;
		try
		{
			process = Process.Start(start);
		}
		catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
		{
			return new ProcessResult(-1, "", "", Message.From(exception));
		}

		if (process is null)
			return new ProcessResult(-1, "", "", Message.Of(MessageCode.LspDidNotStart, executable));

		using (process)
			return await Wait(process, input, timeout, cancel);
	}

	private static async Task<ProcessResult> Wait(Process process, byte[]? input, TimeSpan timeout, CancellationToken cancel)
	{
		using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		limit.CancelAfter(timeout);

		// Reading starts before the input is written: a program that fills its output pipe stops reading its input.
		var output = process.StandardOutput.ReadToEndAsync(limit.Token);
		var error = process.StandardError.ReadToEndAsync(limit.Token);

		try
		{
			await Feed(process, input, limit.Token);
			await process.WaitForExitAsync(limit.Token);

			return new ProcessResult(process.ExitCode, await output, await error);
		}
		catch (OperationCanceledException)
		{
			ChildProcess.Kill(process);
			await ExitedAfterKill(process);
			cancel.ThrowIfCancellationRequested();

			return new ProcessResult(-1, "", "", Message.Of(MessageCode.LspTimedOut, timeout.TotalSeconds.ToString("0")));
		}
	}

	private static async Task ExitedAfterKill(Process process)
	{
		using var bound = new CancellationTokenSource(ExitAfterKillTimeout);
		try
		{
			await process.WaitForExitAsync(bound.Token);
		}
		catch (OperationCanceledException)
		{
			// Ignored: the caller reports the timeout or cancellation, even if the process still runs.
		}
	}

	private static async Task Feed(Process process, byte[]? input, CancellationToken cancel)
	{
		try
		{
			if (input is not null)
				await process.StandardInput.BaseStream.WriteAsync(input, cancel);

			process.StandardInput.Close();
		}
		catch (IOException)
		{
			// Ignored: the program may exit without reading its input, and its exit code shows whether that was an error.
		}
	}
}
