using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

public sealed class PathEndings
{
	private readonly ILookup<string, ModContext> _mods;

	internal PathEndings(IReadOnlyList<ModContext> mods) =>
		_mods = mods.SelectMany(mod => Of(mod.IniPath.Replace('/', '\\')).Select(ending => (Ending: ending, Mod: mod)))
			.ToLookup(e => e.Ending, e => e.Mod, StringComparer.OrdinalIgnoreCase);

	public IEnumerable<ModContext> Find(string ending) => _mods[ending];

	private static IEnumerable<string> Of(string path)
	{
		for (var start = path.IndexOf('\\'); start >= 0; start = path.IndexOf('\\', start + 1))
			yield return path[start..];
	}
}
