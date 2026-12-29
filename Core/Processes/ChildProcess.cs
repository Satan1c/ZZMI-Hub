using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace ZZMI_Hub.Core.Processes;

public static class ChildProcess
{
	public static ProcessStartInfo EndWithParent(ProcessStartInfo start)
	{
		KillWithParentOnWindows(start);

		return start;
	}

	[ExcludeFromCodeCoverage]
	private static void KillWithParentOnWindows(ProcessStartInfo start)
	{
		if (OperatingSystem.IsWindows())
			start.KillOnParentExit = true;
	}

	public static void Kill(Process process)
	{
		try
		{
			process.Kill(entireProcessTree: true);
		}
		catch (InvalidOperationException)
		{
			// Ignored: the process has already ended.
		}
	}
}
