using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Geometry;
using ZZMI_Hub.Data.Generator.Git;
using ZZMI_Hub.Data.Generator.Snapshots;

namespace ZZMI_Hub.Data.Generator;

internal sealed class HistoryBuilder(GitRepository git, bool matchGeometry, IProgress<string>? progress = null)
{
	public BuiltHistory Build(CharacterFolder folder)
	{
		var textures = new TextureReader(git, progress);
		var stale = new StaleDumps(git, folder);
		var (versions, commits) = Versions(folder, textures, stale);
		var history = new CharacterHistory { Name = folder.Name, Versions = versions, Textures = textures.Textures() };
		if (!matchGeometry)
			return new BuiltHistory(folder.Category, history, GeometryDumps: null);

		var geometry = new GeometryLoader(git, folder, commits, stale, progress);
		AddGeometry(history, geometry);

		return new BuiltHistory(folder.Category, history, versions.Count == 0 ? 0 : geometry.CountDumps(versions[^1]));
	}

	private static void AddGeometry(CharacterHistory history, GeometryLoader geometry)
	{
		var versions = history.Versions;
		var matcher = new TransitionMatcher(geometry, geometry);
		history.Transitions = [];

		for (var i = 0; i < versions.Count; i++)
		{
			var next = i + 1 < versions.Count ? versions[i + 1] : null;
			if (next is not null && matcher.Match(versions[i], next) is { Components.Count: > 0 } transition)
				history.Transitions.Add(transition);

			if (next is not null)
				geometry.Keep(next);
		}
	}

	private (List<CharacterVersion> Versions, Dictionary<CharacterVersion, string> Commits) Versions(CharacterFolder folder, TextureReader textures, StaleDumps stale)
	{
		var reader = new SnapshotReader(git, progress);
		var versions = new List<CharacterVersion>();
		var commits = new Dictionary<CharacterVersion, string>();
		var previous = "";

		foreach (var commit in git.Commits(folder.Paths, includeDumps: true))
		{
			var version = reader.Read(folder, commit, stale);
			if (version is null)
				continue;

			textures.Add(folder, commit);

			var fingerprint = FixerDataStore.Fingerprint(version.Components);
			if (fingerprint == previous)
				continue;

			version.Index = versions.Count;
			versions.Add(version);
			commits[version] = commit.Sha;
			previous = fingerprint;
		}

		return (versions, commits);
	}
}
