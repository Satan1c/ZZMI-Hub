using System.Diagnostics;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class StuckFile : IDisposable
{
	private const string OnlyRoot = "Only root can lock a file here.";

	private readonly Action _release;

	private StuckFile(Action release) => _release = release;

	public static StuckFile Locked(string path)
	{
		if (OperatingSystem.IsWindows())
			return new StuckFile(HeldOpen(path));

		Run("/usr/bin/chflags", "uchg", path);

		return new StuckFile(() => Run("/usr/bin/chflags", "nouchg", path));
	}

	public static StuckFile Unnoticed(string path)
	{
		if (OperatingSystem.IsWindows())
		{
			File.SetAttributes(path, FileAttributes.ReadOnly);
			return new StuckFile(HeldOpen(path));
		}

		Run("/bin/chmod", "+a", "everyone deny delete", path);

		return new StuckFile(() => Run("/bin/chmod", "-N", path));
	}

	public void Dispose() => _release();

	private static Action HeldOpen(string path) => File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite).Dispose;

	private static void Run(string program, params string[] arguments)
	{
		Assert.SkipUnless(OperatingSystem.IsMacOS(), OnlyRoot);

		using var process = Process.Start(program, arguments);
		process.WaitForExit();

		Assert.Equal(0, process.ExitCode);
	}
}
