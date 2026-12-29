namespace ZZMI_Hub.Core.Updates;

internal static class Retry
{
	private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(100);

	public static void WhileInUse(Action action, TimeSpan limit)
	{
		for (var end = DateTime.UtcNow + limit; ; Thread.Sleep(Pause))
		{
			try
			{
				action();
				return;
			}
			catch (Exception exception) when (exception is IOException and not FileNotFoundException or UnauthorizedAccessException && DateTime.UtcNow < end)
			{
				// Ignored: the action is tried again after the pause.
			}
		}
	}
}
