using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Geometry;
using ZZMI_Hub.Data.Generator.Git;
using ZZMI_Hub.Data.Generator.Lods.Bones;
using ZZMI_Hub.Data.Generator.Lods.Frames;
using ZZMI_Hub.Data.Generator.Snapshots;

namespace ZZMI_Hub.Data.Generator.Lods;

internal sealed class LodBuilder(GitRepository git, GitRepository assets, bool matchGeometry, IProgress<string>? progress = null)
{
	private readonly SnapshotReader _reader = new(git, progress);
	private readonly Dictionary<CharacterVersion, string> _commits = [];
	private readonly List<(int Level, CharacterVersion Version, GeometryLoader? Geometry)> _read = [];

	public List<LodLevel> Build(LodFolders folders, CharacterVersion latest, CharacterFolder? assetFolder, List<string> notes)
	{
		if (Read(folders.Base) is not { } lodsLod0)
		{
			notes.Add("LoD0 has no readable hash.json");
			return [];
		}

		var assetGeometry = AssetGeometryOf(assetFolder, latest);
		var (lod0, fromAssets, textures) = Lod0Reference.Of(folders.Character, lodsLod0, latest, assetGeometry, notes);

		var lod0Geometry = matchGeometry ? new Lod0Geometry(assetGeometry, latest, GeometryOf(folders.Base), lodsLod0, fromAssets) : null;
		var labels = new LodPartLabels(lod0, textures, lod0Geometry);
		var frames = new LodFrames(lod0, lod0Geometry);

		var levels = folders.Levels.Select(l => Level(l.Level, l.Folder, lod0, labels, frames, notes)).OfType<LodLevel>().ToList();
		frames.Borrow(notes);

		var remaps = new LodBoneRemaps(lod0, lod0Geometry, labels);
		_read.ForEach(r => remaps.Apply(r.Level, r.Version, r.Geometry, notes));
		_read.Clear();

		return levels;
	}

	private GeometryLoader? GeometryOf(CharacterFolder folder) => matchGeometry ? new GeometryLoader(git, folder, _commits, new StaleDumps(git, folder), progress) : null;

	private GeometryLoader? AssetGeometryOf(CharacterFolder? folder, CharacterVersion latest) =>
		matchGeometry && folder is not null && assets.Commits(folder.Paths, includeDumps: true).LastOrDefault() is { } commit
			? new GeometryLoader(assets, folder, new Dictionary<CharacterVersion, string> { [latest] = commit.Sha }, new StaleDumps(assets, folder), progress)
			: null;

	private LodLevel? Level(int level, CharacterFolder folder, CharacterVersion lod0, LodPartLabels labels, LodFrames frames, List<string> notes)
	{
		if (Read(folder) is not { } version)
			return null;

		version.Components.RemoveAll(c => !lod0.Components.Any(b => b.Name.Equals(c.Name, StringComparison.OrdinalIgnoreCase)));

		var geometry = GeometryOf(folder);
		labels.Apply(level, version, geometry, notes);
		frames.Apply(level, version, geometry, notes);
		_read.Add((level, version, geometry));

		return new LodLevel { Level = level, Components = version.Components };
	}

	private CharacterVersion? Read(CharacterFolder folder) =>
		git.Commits([folder.Path], includeDumps: false).LastOrDefault() is { } commit && _reader.Read(folder, commit, new StaleDumps(git, folder)) is { } version
			? Remember(version, commit.Sha)
			: null;

	private CharacterVersion Remember(CharacterVersion version, string commit)
	{
		_commits[version] = commit;
		return version;
	}
}
