using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Core.Mods.Pipeline;

public static class RunAhead
{
	public static Dictionary<ModContext, T> Try<T>(IReadOnlyList<ModContext> mods, int largestGroup, Func<ModContext, T> work) where T : class
	{
		if (mods.Count < 2 || mods[0].Workspace is not { Workers: > 1 } workspace)
			return [];

		var chosen = mods.Where(mod => mod.IsWritten).ToHashSet();
		var namespaces = workspace.Mods.Select(mod => mod.Namespace).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);

		var groups = IndependentMods.Groups(workspace.Mods)
			.Where(group => group.Count <= largestGroup && !group.Any(mod => mod.Skipped) && group.Any(chosen.Contains))
			.OrderByDescending(group => group.Count)
			.ToList();

		return InParallel.Map(groups, workspace.Workers, group => Attempt(group, chosen, namespaces, work))
			.SelectMany(results => results)
			.ToDictionary();
	}

	private static Dictionary<ModContext, T> Attempt<T>(
		IReadOnlyList<ModContext> group, HashSet<ModContext> chosen, HashSet<string> namespaces, Func<ModContext, T> work) where T : class
	{
		var workspace = group[0].Workspace.CopyToRunAhead(group, namespaces);
		var results = new Dictionary<ModContext, T>();

		foreach (var (mod, ahead) in group.Zip(workspace.Loaded))
		{
			if (chosen.Contains(mod) && OrNull(work, ahead) is { } result)
				results[mod] = result;

			if (workspace.NeededOthers)
				return [];
		}

		return results;
	}

	private static T? OrNull<T>(Func<ModContext, T> work, ModContext ahead) where T : class
	{
		try
		{
			return work(ahead);
		}
		catch (Exception)
		{
			// Ignored: at its turn, the mod fails again and reports the error.
			return null;
		}
	}
}
