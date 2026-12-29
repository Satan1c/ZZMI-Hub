using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.DhashFilter.Draws;

internal sealed class SharedDraws(FixerIndex index)
{
	private readonly Dictionary<IniSection, Mesh> _meshes = [];

	private sealed record Mesh(string? Hash, int? FirstIndex, HashSet<(string Owner, int Version, int? Lod)> Components);

	public static bool ActsOnDraws(IniSection section) =>
		section.Kind is IniSectionKind.TextureOverride or IniSectionKind.ShaderOverride or IniSectionKind.ShaderRegex;

	public bool Share(IniSection first, IniSection second)
	{
		if (!ActsOnDraws(first) || !ActsOnDraws(second))
			return false;

		var (one, other) = (MeshOf(first), MeshOf(second));

		if (one.Hash is null || other.Hash is null)
			return true;

		return (one.FirstIndex is null || other.FirstIndex is null || one.FirstIndex == other.FirstIndex)
			&& (one.Hash.Equals(other.Hash, StringComparison.OrdinalIgnoreCase) || one.Components.Overlaps(other.Components));
	}

	public static string? HashOf(IniSection section) =>
		section.Kind == IniSectionKind.TextureOverride ? section.Setting("hash")?.Trim() : null;

	public HashSet<string> HashesOf(IEnumerable<IniSection> sections)
	{
		var hashes = sections.Select(section => MeshOf(section).Hash).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
		var components = hashes.SelectMany(MeshRefs).Select(r => r.Component).Distinct().ToList();

		hashes.UnionWith(components.SelectMany(c => new[] { c.Ib, c.Position, c.Blend, c.Texcoord, c.Draw }).OfType<string>());

		return hashes;
	}

	private Mesh MeshOf(IniSection section)
	{
		if (!_meshes.TryGetValue(section, out var mesh))
			_meshes[section] = mesh = Read(section);

		return mesh;
	}

	private Mesh Read(IniSection section)
	{
		if (HashOf(section) is not { } hash)
			return new Mesh(null, null, []);

		return new Mesh(hash, section.IntSetting("match_first_index"), [.. MeshRefs(hash).Select(r => (r.Owner, r.Version.Index, r.Lod))]);
	}

	private IEnumerable<HashRef> MeshRefs(string hash) => index.Find(hash).Where(r => r.Kind != HashKind.Texture);
}
