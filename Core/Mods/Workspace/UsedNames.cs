using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

public sealed class UsedNames
{
	private readonly Dictionary<string, int> _users = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, HashSet<string>> _counted = new(StringComparer.Ordinal);
	private readonly HashSet<ModContext> _outdated;

	internal UsedNames(IEnumerable<ModContext> mods) => _outdated = [.. mods];

	internal void Outdate(ModContext mod) => _outdated.Add(mod);

	public bool IsUsedOutside(ModContext mod, string name)
	{
		CountOutdated(mod.IniPath);

		var own = _counted.TryGetValue(mod.IniPath, out var names) && names.Contains(name) ? 1 : 0;

		return _users.GetValueOrDefault(name) > own;
	}

	public static IEnumerable<string> In(IniDocument ini) =>
		ini.Walk()
			.Where(e => e.Section.Kind is not (IniSectionKind.Include or IniSectionKind.Resource))
			.SelectMany(e => new[] { ModAnalysis.ResourceName(e.Entry.ValueCode), e.Entry.Key });

	private void CountOutdated(string asking)
	{
		foreach (var mod in _outdated.Where(mod => mod.IniPath != asking).ToList())
		{
			Count(mod);
			_outdated.Remove(mod);
		}
	}

	private void Count(ModContext mod)
	{
		foreach (var name in _counted.GetValueOrDefault(mod.IniPath) ?? [])
			_users[name]--;

		var names = In(mod.Document).ToHashSet(StringComparer.OrdinalIgnoreCase);
		_counted[mod.IniPath] = names;

		foreach (var name in names)
			_users[name] = _users.GetValueOrDefault(name) + 1;
	}
}
