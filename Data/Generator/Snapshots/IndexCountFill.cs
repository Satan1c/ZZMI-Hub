using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.Generator.Snapshots;

internal static class IndexCountFill
{
	public static void Fill(ComponentSnapshot component, int? total, Action<string>? warn)
	{
		var parts = component.Parts.OrderBy(p => p.FirstIndex).ToList();
		for (var i = 0; i < parts.Count; i++)
		{
			var end = i + 1 < parts.Count ? parts[i + 1].FirstIndex : total;
			if (parts[i].IndexCount is { } known)
				WarnOnOverlap(component, parts[i], known, end, warn);
			else if (end is { } stop)
				parts[i].IndexCount = Gap(stop - parts[i].FirstIndex);
		}
	}

	private static int? Gap(int length) => length > 0 && length % 3 == 0 ? length : null;

	private static void WarnOnOverlap(ComponentSnapshot component, PartSnapshot part, int count, int? end, Action<string>? warn)
	{
		if (end is { } stop && part.FirstIndex + count > stop)
			warn?.Invoke($"{component.Name} part {part.Class}: {Plural.Count(count, "index", "indices")} from {part.FirstIndex} {Plural.Of(count, "runs", "run")} past {stop}");
	}
}
