namespace ZZMI_Hub.Core.Ini.Queries;

public static class DepthFirst
{
	public static IEnumerable<T> Walk<T>(IEnumerable<T> items, Func<T, IEnumerable<T>> inside)
	{
		var open = new Stack<IEnumerator<T>>();
		open.Push(items.GetEnumerator());

		while (open.TryPeek(out var level))
		{
			if (!level.MoveNext())
			{
				open.Pop().Dispose();
				continue;
			}

			// The items inside are walked before this enumerator moves on, so an iterator can use their result.
			yield return level.Current;
			open.Push(inside(level.Current).GetEnumerator());
		}
	}

	public static void Run<T>(T first, Func<T, IEnumerable<T>> steps)
	{
		foreach (var _ in Walk([first], steps))
		{
		}
	}
}
