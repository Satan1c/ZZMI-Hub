using System.Diagnostics;

namespace ZZMI_Hub.Core.Updates;

public enum StartOutcome
{
	Shown,
	Ended,
	StillStarting,
}

public static class StartWatch
{
	public static readonly TimeSpan DefaultLimit = TimeSpan.FromSeconds(30);
	private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(100);

	public static async Task<StartOutcome> Wait(string marker, Func<bool> hasEnded, TimeSpan limit)
	{
		for (var clock = Stopwatch.StartNew(); ; await Task.Delay(Pause))
		{
			// Asked before the file is looked for, because the program can show its window and close in between.
			var ended = hasEnded();

			if (!File.Exists(marker))
				return StartOutcome.Shown;
			if (ended)
				return StartOutcome.Ended;
			if (clock.Elapsed >= limit)
				return StartOutcome.StillStarting;
		}
	}
}
