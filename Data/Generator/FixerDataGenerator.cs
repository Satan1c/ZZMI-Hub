using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Git;
using ZZMI_Hub.Data.Generator.Snapshots;

namespace ZZMI_Hub.Data.Generator;

public sealed record GeneratorOptions
{
	public IReadOnlyList<string> Categories { get; init; } = ["PlayerCharacterData"];

	public IReadOnlyList<string>? Characters { get; init; }

	public bool MatchGeometry { get; init; } = true;

	public int Parallelism { get; init; } = Math.Max(1, Environment.ProcessorCount);
}

public static class FixerDataGenerator
{
	public static FixerDatabase Generate(GitRepository repository, string sourceLabel, GeneratorOptions options, IProgress<string>? progress = null)
	{
		var folders = CharacterFolder.Discover(repository, options.Categories)
			.Where(f => options.Characters is null || options.Characters.Contains(f.Name, StringComparer.OrdinalIgnoreCase))
			.ToList();
		progress?.Report($"Found {Plural.Count(folders.Count, "character", "characters")} in {string.Join(", ", options.Categories)}");

		var built = new BuiltHistory[folders.Count];
		Parallel.For(
			0,
			folders.Count,
			new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, options.Parallelism) },
			i => built[i] = BuildOne(repository, folders[i], options, progress));

		var characters = built.Select(b => b.History).Where(history => history.Versions.Count > 0).ToList();
		DumpCoverage.Report(built, progress);

		return new FixerDatabase
		{
			Generated = repository.HeadDate(),
			Source = $"{sourceLabel}@{repository.Head()}",
			Characters = characters,
			SharedHashes = SharedHashes.Of(characters),
		};
	}

	private static BuiltHistory BuildOne(GitRepository repository, CharacterFolder folder, GeneratorOptions options, IProgress<string>? progress)
	{
		var built = new HistoryBuilder(repository, options.MatchGeometry, progress).Build(folder);
		var history = built.History;
		var splits = history.Transitions.SelectMany(t => t.Components).Count(c => c.IsSplit);
		var versions = Plural.Count(history.Versions.Count, "version", "versions");
		var transitions = Plural.Count(history.Transitions.Count, "transition", "transitions");
		progress?.Report($"{folder.Path}: {versions}, {transitions}{(splits > 0 ? $", {Plural.Count(splits, "split", "splits")}" : "")}");

		return built;
	}
}
