using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Tools.Shared.Ini.Renames;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Strides;

internal sealed class ResourceStrides
{
	private readonly Dictionary<string, List<string>> _sources = new(StringComparer.OrdinalIgnoreCase);
	private readonly ModAnalysis _analysis;

	private ResourceStrides(NamespaceCache cache)
	{
		_analysis = cache.Members[0].NamespaceAnalysis;

		foreach (var entry in cache.Members.SelectMany(member => member.Ini.Walk()))
			AddSource(entry);
	}

	public static ResourceStrides Of(NamespaceCache cache) => cache.Feature(created => new ResourceStrides(created));

	public int? Of(ResourceInfo? resource) => resource is null ? null : Resolve(resource);

	private void AddSource(ScopedEntry entry)
	{
		var key = entry.Entry.Key;
		if (!key.StartsWith("Resource", StringComparison.OrdinalIgnoreCase)
			|| CopyOperands.Parse(entry.Entry.ValueCode) is not { } operand)
			return;

		if (!_sources.TryGetValue(key, out var sources))
			_sources[key] = sources = [];

		sources.Add(operand.Source);
	}

	private int? Resolve(ResourceInfo resource)
	{
		var visiting = new HashSet<string>();
		var search = new Search(resource);
		DepthFirst.Run(search, inner => Resolve(inner, visiting));

		return search.Stride;
	}

	private IEnumerable<Search> Resolve(Search search, HashSet<string> visiting)
	{
		var resource = search.Resource;
		if (search.Stride is not null || !visiting.Add(resource.Name) || !_sources.TryGetValue(resource.Name, out var names))
			yield break;

		var sources = names.Select(_analysis.ResourceNamed).OfType<ResourceInfo>().Select(source => new Search(source)).ToList();
		foreach (var source in sources)
			yield return source;

		visiting.Remove(resource.Name);

		if (sources.Select(source => source.Stride).Distinct().ToList() is [{ } stride])
			search.Stride = stride;
	}

	private sealed class Search(ResourceInfo resource)
	{
		public ResourceInfo Resource => resource;

		public int? Stride { get; set; } = resource.Stride;
	}
}
