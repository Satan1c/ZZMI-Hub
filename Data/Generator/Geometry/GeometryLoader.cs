using System.Numerics;
using ZZMI_Hub.Core.Buffers.Conversion;
using ZZMI_Hub.Core.Buffers.Dumps;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Git;
using ZZMI_Hub.Data.Generator.Snapshots;

namespace ZZMI_Hub.Data.Generator.Geometry;

internal sealed class GeometryLoader(
	GitRepository git, CharacterFolder folder, IReadOnlyDictionary<CharacterVersion, string> commits, StaleDumps stale, IProgress<string>? progress = null)
{
	private static readonly HashSet<string> Wanted = ["POSITION0", "BLENDWEIGHTS0", "BLENDWEIGHT0", "BLENDINDICES0"];

	private readonly Dictionary<string, List<string>> _files = [];
	private readonly Dictionary<string, ComponentGeometry> _cache = [];
	private readonly Dictionary<string, (string Commit, ComponentSnapshot Component)> _origins = [];
	private readonly HashSet<(string Commit, string Component)> _unreadable = [];
	private readonly WarningLog _warnings = new(progress);

	public ComponentGeometry? Load(CharacterVersion version, ComponentSnapshot component)
	{
		if (!component.HasGeometry)
			return null;

		var key = KeyOf(component);
		if (_cache.TryGetValue(key, out var cached))
			return cached;

		var (commit, origin) = _origins.TryGetValue(key, out var first) ? first : (commits[version], component);

		if (Read(commit, origin) is not { } geometry)
			return null;

		_origins[key] = (commit, origin);
		return _cache[key] = geometry;
	}

	public int CountDumps(CharacterVersion version)
	{
		var commit = commits[version];

		return version.Components.Count(c => c.HasGeometry && !_unreadable.Contains((commit, c.Name)) && FindDump(commit, c) is not null);
	}

	public void Keep(CharacterVersion version)
	{
		var used = version.Components.Select(KeyOf).ToHashSet();
		foreach (var key in _cache.Keys.Where(key => !used.Contains(key)).ToList())
			_cache.Remove(key);
	}

	private static string KeyOf(ComponentSnapshot component) =>
		$"{component.Name}|{component.Position}|{component.Ib}|{component.Blend}";

	private ComponentGeometry? Read(string commit, ComponentSnapshot component)
	{
		if (FindDump(commit, component) is not { } dump)
			return null;

		try
		{
			var reader = ReaderOf(commit, dump);
			var vertices = reader.ReadVertices(dump.Path, Wanted.Contains);
			var parts = new VertexParts(git, commit, dump, reader, _warnings);

			return new ComponentGeometry
			{
				Component = component.Name,
				Positions = Positions(vertices),
				Skins = SkinTable.Of(vertices),
				PartOf = parts.Of(component, Files(commit), vertices.Count),
			};
		}
		catch (InvalidDataException problem)
		{
			_warnings.Add($"{problem.Message}; no geometry for {component.Name}");
			_unreadable.Add((commit, component.Name));
			return null;
		}
	}

	private IDumpReader ReaderOf(string commit, DumpFile dump)
	{
		if (!dump.IsBinary)
			return new TextDumpReader(file => git.Show(commit, file)!);

		var header = DumpHeader.Parse(git.Show(commit, dump.HeaderPath)!);
		if (header.Layout is not { Stride: > 0, Fits: true } layout || layout.Find("POSITION0") is null)
			throw new InvalidDataException($"{dump.HeaderPath}: no usable vertex layout");

		return new BinaryDumpReader(header, file => git.ShowBytes(commit, file)!);
	}

	private DumpFile? FindDump(string commit, ComponentSnapshot component)
	{
		var stem = DumpFiles.Stem(folder.PathAt(git, commit), component.Name);
		if (DumpFiles.VertexDump(Files(commit), component.Position!, stem) is not { } dump)
			return null;

		var origin = dump.IsUnhashed ? stale.OriginOf(commit, component, dump) : DumpOrigin.ThisVersion;
		if (origin == DumpOrigin.ThisVersion)
			return dump;

		if (origin == DumpOrigin.OlderVersion)
			_warnings.Add($"{dump.Path}: older than position hash {component.Position}; no geometry for {component.Name}");

		return null;
	}

	private List<string> Files(string commit)
	{
		if (!_files.TryGetValue(commit, out var files))
			_files[commit] = files = git.ListFiles(commit, folder.PathAt(git, commit));

		return files;
	}

	private static Vector3[] Positions(List<Vertex> vertices)
	{
		var positions = new Vector3[vertices.Count];
		for (var i = 0; i < positions.Length; i++)
		{
			if (vertices[i].TryGetValue("POSITION0", out var p))
				positions[i] = new Vector3((float)p[0], (float)p[1], (float)p[2]);
		}

		return positions;
	}
}
