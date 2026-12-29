using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Git;
using ZZMI_Hub.Data.Generator.Lods;
using ZZMI_Hub.Data.Generator.Snapshots;

namespace ZZMI_Hub.Data.Generator;

public static class LodGenerator
{
	public static void Add(FixerDatabase database, GitRepository assets, GitRepository repository, string sourceLabel, GeneratorOptions options, IProgress<string>? progress = null)
	{
		var characters = database.Characters
			.GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.Versions.Count > 0 ? c.Versions[^1].Date : default).ThenBy(c => c.Name, StringComparer.Ordinal).First()!, StringComparer.OrdinalIgnoreCase);
		var assetFolders = AssetFolders(assets, options);
		var folders = LodFolders.Discover(repository)
			.Where(f => options.Characters is null || options.Characters.Contains(f.Character, StringComparer.OrdinalIgnoreCase))
			.ToList();

		Parallel.ForEach(
			folders,
			new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, options.Parallelism) },
			f => AddOne(characters.GetValueOrDefault(f.Character), f, assetFolders.GetValueOrDefault(f.Character), assets, repository, options, progress));

		var lodDate = repository.HeadDate();
		if (lodDate > database.Generated)
			database.Generated = lodDate;

		database.Source += $"; lods {sourceLabel}@{repository.Head()}";
	}

	private static Dictionary<string, CharacterFolder> AssetFolders(GitRepository assets, GeneratorOptions options) =>
		CharacterFolder.Discover(assets, options.Categories)
			.Where(f => options.Characters is null || options.Characters.Contains(f.Name, StringComparer.OrdinalIgnoreCase))
			.GroupBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(g => g.Key, g => g.OrderByDescending(f => assets.Commits(f.Paths, includeDumps: true).LastOrDefault()?.Date).First(), StringComparer.OrdinalIgnoreCase);

	private static void AddOne(CharacterHistory? character, LodFolders folders, CharacterFolder? assetFolder, GitRepository assets, GitRepository repository, GeneratorOptions options, IProgress<string>? progress)
	{
		if (character is not { Versions.Count: > 0 })
		{
			progress?.Report($"{folders.Character} LoDs: no such character in the asset history; skipped");
			return;
		}

		var notes = new List<string>();
		character.Lods = new LodBuilder(repository, assets, options.MatchGeometry, progress).Build(folders, character.Versions[^1], assetFolder, notes);
		progress?.Report($"{folders.Character}: LoD {string.Join(", ", character.Lods.Select(l => l.Level))}{string.Concat(notes.Select(n => "; " + n))}");
	}
}
