using ZZMI_Hub.Data.FixerData.Dumps;
using ZZMI_Hub.Data.Generator.Git;
using ZZMI_Hub.Data.Generator.Snapshots;

namespace ZZMI_Hub.Data.Generator.Lods;

internal sealed record LodFolders(
	string Character, CharacterFolder Base, IReadOnlyList<(int Level, CharacterFolder Folder)> Levels)
{
	public static List<LodFolders> Discover(GitRepository git) =>
		LodFolderNames.Group(TopTwoLevels(git.Lines("ls-tree", "-d", "-r", "--name-only", "HEAD")))
			.Select(g => new LodFolders(g.Character, Folder(g.Base), [.. g.Levels.Select(l => (l.Level, Folder(l.Folder)))]))
			.ToList();

	private static IEnumerable<string> TopTwoLevels(IEnumerable<string> paths) =>
		paths.Where(path => LodFolderNames.Depth(path) <= 1);

	private static CharacterFolder Folder(string path) => new(LodFolderNames.Parent(path), LodFolderNames.Leaf(path));
}
