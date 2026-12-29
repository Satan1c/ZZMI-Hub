using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Core.Mods.Analysis;

public sealed partial class ModAnalysis
{
	private const int MaxCallDepth = 8;
	private const string CopyOption = "(?:copy|copy_desc|copy_description|ref|reference|unless_null|mono|set_viewport|no_view_cache|raw|resolve_msaa)";

	private readonly Func<string, ResolvedSection?> _resolve;
	private readonly string _iniDirectory;
	private readonly ModFiles _files;
	private readonly Dictionary<IniSection, ResourceInfo> _shared = [];
	private readonly Lazy<IReadOnlyList<OverrideInfo>> _overrides;

	private ModAnalysis(IniDocument ini, string iniDirectory, ModFiles files, Dictionary<string, ResourceInfo> resources, Func<string, ResolvedSection?> resolve)
	{
		_resolve = resolve;
		_iniDirectory = iniDirectory;
		_files = files;
		Resources = resources;
		_overrides = new(() => ini.OfKind(IniSectionKind.TextureOverride).Select(BuildOverride).ToList());
	}

	public IReadOnlyDictionary<string, ResourceInfo> Resources { get; }

	public IReadOnlyList<OverrideInfo> Overrides => _overrides.Value;

	[GeneratedRegex($@"^(?:{CopyOption}\s+)+|(?:\s+{CopyOption})+$", RegexOptions.IgnoreCase)]
	private static partial Regex CopyOptionsRegex();

	[GeneratedRegex($@"^(?:ib|vb\d+|[vphdcg]s-t\d+|{SlotPatterns.TextureFilter}|this|Resource\\.+)$", RegexOptions.IgnoreCase)]
	private static partial Regex BindingKeyRegex();

	public static ModAnalysis Build(IniDocument ini, string iniDirectory, ModFiles files, Func<string, ResolvedSection?>? resolve = null)
	{
		var resources = ini.OfKind(IniSectionKind.Resource)
			.GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
			.Select(g => g.First())
			.ToDictionary(
				s => s.Name,
				s => new ResourceInfo(s, iniDirectory, files),
				StringComparer.OrdinalIgnoreCase);

		return new ModAnalysis(ini, iniDirectory, files, resources, resolve ?? (name => ini.Find(name) is { } found ? new ResolvedSection(found, ini) : null));
	}

	public ResourceInfo? ResourceNamed(string name) => Resources.GetValueOrDefault(name) ?? SharedResource(name);

	public static string ResourceName(string reference) => CopyOptionsRegex().Replace(reference.Trim(), "");

	public IEnumerable<ScopedEntry> Expand(IniSection section) => Inline(section, [], [], 0);

	private OverrideInfo BuildOverride(IniSection section)
	{
		var entries = Expand(section).ToList();
		return new OverrideInfo
		{
			Section = section,
			Entries = entries,
			Bindings = entries.Select(Binding).OfType<ResourceBinding>().ToList(),
			Draws = entries.Select(DrawCall.From).OfType<DrawCall>().ToList(),
			Layouts = entries.Select(LayoutDeclaration.From).OfType<LayoutDeclaration>().ToList(),
		};
	}

	private IEnumerable<ScopedEntry> Inline(IniSection section, IReadOnlyList<BranchScope> outer, HashSet<string> visiting, int depth)
	{
		visiting.Add(section.Name);
		foreach (var entry in section.Walk())
		{
			var scoped = outer.Count == 0 ? entry : entry with { Scope = [.. outer, .. entry.Scope] };
			var called = entry.Entry.Is("run") ? _resolve(entry.Entry.ValueCode)?.Section : null;

			if (called is null || depth >= MaxCallDepth || visiting.Contains(called.Name))
			{
				yield return scoped;
				continue;
			}

			foreach (var inner in Inline(called, scoped.Scope, visiting, depth + 1))
				yield return inner;
		}

		visiting.Remove(section.Name);
	}

	private ResourceBinding? Binding(ScopedEntry entry)
	{
		if (!BindingKeyRegex().IsMatch(entry.Entry.Key) || string.IsNullOrEmpty(entry.Entry.ValueCode))
			return null;

		var name = ResourceName(entry.Entry.ValueCode);
		var resource = ResourceNamed(name);
		if (resource is null && !name.StartsWith("Resource", StringComparison.OrdinalIgnoreCase))
			return null;

		return new ResourceBinding(entry, entry.Entry.Key, name, resource);
	}

	private ResourceInfo? SharedResource(string name)
	{
		if (_resolve(name) is not { Section.Kind: IniSectionKind.Resource } found)
			return null;

		if (!_shared.TryGetValue(found.Section, out var info))
			_shared[found.Section] = info = new ResourceInfo(found.Section, found.Document.Path is { } path ? Path.GetDirectoryName(path)! : _iniDirectory, _files);

		return info;
	}
}
