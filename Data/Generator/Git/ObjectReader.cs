using System.Diagnostics;
using System.Text;
using ZZMI_Hub.Core.Git;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Data.Generator.Git;

internal sealed class ObjectReader(string workingDirectory) : IDisposable
{
	private static readonly TimeSpan ExitPatience = TimeSpan.FromSeconds(5);

	private readonly object _gate = new();
	private readonly byte[] _skipped = new byte[8192];
	private Process? _process;
	private Stream? _output;

	public GitObject? Read(string name, int maxContent = int.MaxValue)
	{
		lock (_gate)
		{
			try
			{
				Start();
				_process!.StandardInput.Write(name + "\n");

				return Parse(HeaderLine(), maxContent);
			}
			catch (IOException)
			{
				Stop();

				return null;
			}
		}
	}

	public void Dispose()
	{
		lock (_gate)
			Stop();
	}

	internal static void Finish(Process process, TimeSpan patience)
	{
		CloseInput(process);

		if (!process.WaitForExit(patience))
		{
			process.Kill(entireProcessTree: true);
			process.WaitForExit();
		}
	}

	private static void CloseInput(Process process)
	{
		try
		{
			process.StandardInput.Close();
		}
		catch (IOException)
		{
			// Ignored: git has already died, which breaks the pipe.
		}
	}

	private void Stop()
	{
		if (_process is null)
			return;

		Finish(_process, ExitPatience);
		_output?.Dispose();
		_process.Dispose();
		_process = null;
		_output = null;
	}

	private void Start()
	{
		if (_process is not null)
			return;

		var start = GitProcess.StartInfo(["cat-file", "--batch"], workingDirectory);
		start.RedirectStandardOutput = true;
		start.RedirectStandardError = true;
		start.StandardInputEncoding = new UTF8Encoding(false);
		_process = Process.Start(start) ?? throw new MessageException(MessageCode.CouldNotStart, GitProcess.Program);

		// Nobody needs the error output of git, but git could block on a full pipe.
		_process.BeginErrorReadLine();
		_output = new BufferedStream(_process.StandardOutput.BaseStream, 1 << 16);
	}

	private GitObject? Parse(string header, int maxContent)
	{
		var parts = header.Split(' ');
		if (parts.Length < 3 || !long.TryParse(parts[^1], out var size))
			return null;

		var content = new byte[Math.Min(size, maxContent)];
		_output!.ReadExactly(content);
		Skip(size - content.Length + 1);

		return new GitObject(parts[0], parts[^2], size, content);
	}

	private string HeaderLine()
	{
		var line = new List<byte>();
		Span<byte> next = stackalloc byte[1];

		for (_output!.ReadExactly(next); next[0] != '\n'; _output.ReadExactly(next))
			line.Add(next[0]);

		return Encoding.UTF8.GetString([.. line]);
	}

	private void Skip(long count)
	{
		while (count > 0)
		{
			var chunk = (int)Math.Min(count, _skipped.Length);
			_output!.ReadExactly(_skipped, 0, chunk);
			count -= chunk;
		}
	}
}
