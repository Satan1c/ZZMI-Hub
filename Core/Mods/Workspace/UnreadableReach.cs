using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

internal sealed record FailedFile(string Ini, Message Reason, bool IsContentKnown = false)
{
	public string Folder => Path.GetDirectoryName(Ini)!;
}

internal sealed class UnreadableReach(ModWorkspace workspace, IReadOnlyList<FailedFile> unreadable)
{
	private readonly Dictionary<ModContext, ModReferences> _references = [];
	private readonly List<FailedFile> _unknown = [.. unreadable.Where(file => !file.IsContentKnown)];
	private readonly HashSet<string> _declared = new(StringComparer.OrdinalIgnoreCase);
	private readonly Lazy<LoaderInstall?> _install = new(() => Installed(workspace));
	private List<ModContext> _loaded = [];

	public Dictionary<ModContext, FailedFile> Affected()
	{
		var causes = unreadable.ToDictionary(ModOf);
		_loaded = [.. workspace.Mods.Where(mod => !causes.ContainsKey(mod))];
		_declared.UnionWith(workspace.Mods.Select(mod => mod.Ini.Namespace).OfType<string>());

		foreach (var mod in _loaded)
		{
			if (Direct(mod) is { } file)
				causes[mod] = file;
		}

		Spread(causes);

		return causes;
	}

	private static LoaderInstall? Installed(ModWorkspace workspace)
	{
		try
		{
			return LoaderInstall.Find(workspace.Root, workspace.Files, null);
		}
		catch (MessageException)
		{
			return null;
		}
	}

	private ModContext ModOf(FailedFile file) =>
		workspace.Mods.First(mod => mod.IniPath.Equals(file.Ini, StringComparison.OrdinalIgnoreCase));

	private FailedFile? Direct(ModContext mod) =>
		_unknown.FirstOrDefault(file => InFamily(file.Folder, mod.Directory) || LoadsFrom(file.Folder, mod))
		?? (UsesUnknownNamespace(mod) ? _unknown.FirstOrDefault() : null);

	private void Spread(Dictionary<ModContext, FailedFile> causes)
	{
		var reached = new Queue<ModContext>(causes.Keys);

		while (reached.TryDequeue(out var left))
		{
			foreach (var mod in _loaded.Where(mod => !causes.ContainsKey(mod) && Shares(left, mod)))
			{
				causes[mod] = causes[left];
				reached.Enqueue(mod);
			}
		}
	}

	private bool Shares(ModContext first, ModContext second) =>
		Spaces(first).Overlaps(Spaces(second)) || References(first).Files.Overlaps(References(second).Files);

	private HashSet<string> Spaces(ModContext mod)
	{
		var spaces = new HashSet<string>(References(mod).Namespaces.Where(_declared.Contains), StringComparer.OrdinalIgnoreCase);
		if (mod.Ini.Namespace is { } own)
			spaces.Add(own);

		return spaces;
	}

	private bool UsesUnknownNamespace(ModContext mod) => References(mod).Namespaces.Any(space => !IsKnown(space));

	private bool IsKnown(string space) =>
		_declared.Contains(space) || ZzmiGlobals.IsKnownNamespace(space) || _install.Value?.Defines(space) == true;

	private bool LoadsFrom(string folder, ModContext mod) => References(mod).Files.Any(file => IsWithin(folder, file));

	private ModReferences References(ModContext mod)
	{
		if (!_references.TryGetValue(mod, out var references))
			_references[mod] = references = ModReferences.Of(mod);

		return references;
	}

	private static bool InFamily(string first, string second) => IsWithin(first, second) || IsWithin(second, first);

	internal static bool IsWithin(string folder, string path) =>
		path.Equals(folder, StringComparison.OrdinalIgnoreCase)
		|| path.StartsWith(Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
