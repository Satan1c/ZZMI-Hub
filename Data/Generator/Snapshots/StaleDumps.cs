using ZZMI_Hub.Data.FixerData.Dumps;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Git;

namespace ZZMI_Hub.Data.Generator.Snapshots;

internal enum DumpOrigin
{
	ThisVersion,
	OlderVersion,
	NewerVersion,
}

internal sealed class StaleDumps(GitRepository git, CharacterFolder folder)
{
	private Dictionary<(string Component, string Blob), List<string>>? _positions;

	public DumpOrigin OriginOf(string commit, ComponentSnapshot component, DumpFile dump)
	{
		_positions ??= Positions();
		if (!_positions.TryGetValue((component.Name, git.BlobId(commit, dump.Path)!), out var positions))
			return DumpOrigin.ThisVersion;

		var owner = OwnerIndex(component.Name, positions);
		var current = IndexOf(positions, component.Position);
		if (current == owner)
			return DumpOrigin.ThisVersion;

		return current >= 0 && current < owner ? DumpOrigin.NewerVersion : DumpOrigin.OlderVersion;
	}

	private int OwnerIndex(string component, List<string> positions)
	{
		var confirmed = positions.FindLastIndex(p => ConfirmedDumps.Contains(folder.Name, component, p));

		return confirmed >= 0 ? confirmed : 0;
	}

	private static int IndexOf(List<string> positions, string? position) =>
		positions.FindIndex(p => p.Equals(position, StringComparison.OrdinalIgnoreCase));

	private Dictionary<(string, string), List<string>> Positions()
	{
		var positions = new Dictionary<(string, string), List<string>>();
		foreach (var commit in git.Commits(folder.Paths, includeDumps: true))
		{
			var path = folder.PathAt(git, commit.Sha);
			if (git.Show(commit.Sha, $"{path}/hash.json") is not { } json || HashJson.Read(json) is not { } components)
				continue;

			foreach (var component in components.Where(c => c.HasGeometry))
			{
				var dump = DumpFile.Unhashed(DumpFiles.Stem(path, component.Name));
				if (git.BlobId(commit.Sha, dump.Path) is { } blob)
					AddPosition(positions, (component.Name, blob), component.Position!);
			}
		}

		return positions;
	}

	private static void AddPosition(Dictionary<(string, string), List<string>> positions, (string, string) dump, string position)
	{
		if (!positions.TryGetValue(dump, out var known))
			positions[dump] = known = [];

		if (IndexOf(known, position) < 0)
			known.Add(position);
	}
}
