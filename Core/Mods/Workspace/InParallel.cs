using System.Runtime.ExceptionServices;

namespace ZZMI_Hub.Core.Mods.Workspace;

internal static class InParallel
{
	private readonly record struct Outcome<T>(T? Value, ExceptionDispatchInfo? Error);

	public static TResult[] Map<T, TResult>(IReadOnlyList<T> items, int workers, Func<T, TResult> work)
	{
		if (workers <= 1 || items.Count < 2)
			return [.. items.Select(work)];

		var outcomes = new Outcome<TResult>[items.Count];
		Parallel.For(0, items.Count, new ParallelOptions { MaxDegreeOfParallelism = workers }, i => outcomes[i] = Try(work, items[i]));

		foreach (var outcome in outcomes)
			outcome.Error?.Throw();

		return [.. outcomes.Select(outcome => outcome.Value!)];
	}

	private static Outcome<TResult> Try<T, TResult>(Func<T, TResult> work, T item)
	{
		try
		{
			return new Outcome<TResult>(work(item), null);
		}
		catch (Exception exception)
		{
			return new Outcome<TResult>(default, ExceptionDispatchInfo.Capture(exception));
		}
	}
}
