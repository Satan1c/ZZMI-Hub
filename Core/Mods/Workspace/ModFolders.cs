using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

public sealed class ModFolders
{
	private readonly ILookup<string, (int Position, ModContext Mod)> _directly;
	private readonly ILookup<string, (int Position, ModContext Mod)> _within;

	internal ModFolders(IReadOnlyList<ModContext> mods)
	{
		var placed = mods.Select((mod, position) => (Position: position, Mod: mod)).ToList();

		_directly = placed.ToLookup(p => p.Mod.Directory, StringComparer.OrdinalIgnoreCase);
		_within = placed.SelectMany(p => Parents(p.Mod.Directory).Prepend(p.Mod.Directory).Select(folder => (Folder: folder, Placed: p)))
			.ToLookup(p => p.Folder, p => p.Placed, StringComparer.OrdinalIgnoreCase);
	}

	public IEnumerable<ModContext> Directly(string folder) => _directly[folder].Select(p => p.Mod);

	public IEnumerable<ModContext> Within(string folder) => _within[folder].Select(p => p.Mod);

	public IEnumerable<ModContext> WithinOrAbove(string folder) =>
		_within[folder].Concat(Parents(folder).SelectMany(parent => _directly[parent])).OrderBy(p => p.Position).Select(p => p.Mod);

	private static IEnumerable<string> Parents(string folder)
	{
		for (var parent = Path.GetDirectoryName(folder); parent is not null; parent = Path.GetDirectoryName(parent))
			yield return parent;
	}
}
