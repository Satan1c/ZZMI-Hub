using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

internal static class IndependentMods
{
	public static IReadOnlyList<IReadOnlyList<ModContext>> Groups(IReadOnlyList<ModContext> mods)
	{
		var bySpace = mods.Where(mod => mod.Namespace is not null).ToLookup(mod => mod.Namespace!, StringComparer.OrdinalIgnoreCase);
		var groupOf = new Dictionary<ModContext, int>();
		var count = 0;

		foreach (var mod in mods)
		{
			if (!groupOf.ContainsKey(mod))
				Mark(mod, count++, groupOf, bySpace);
		}

		return [.. mods.GroupBy(mod => groupOf[mod]).Select(group => group.ToList())];
	}

	private static void Mark(ModContext first, int group, Dictionary<ModContext, int> groupOf, ILookup<string, ModContext> bySpace)
	{
		var pending = new Stack<ModContext>([first]);

		while (pending.TryPop(out var mod))
		{
			if (!groupOf.TryAdd(mod, group))
				continue;

			var sharing = mod.Namespace is { } space ? bySpace[space] : [];

			foreach (var neighbour in RelatedMods.Of(mod).Concat(sharing).Where(other => !groupOf.ContainsKey(other)))
				pending.Push(neighbour);
		}
	}
}
