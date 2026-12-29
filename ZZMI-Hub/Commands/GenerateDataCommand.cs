using System.Diagnostics;
using System.Globalization;
using ZZMI_Hub.Cli;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.FixerData.Storage;
using ZZMI_Hub.Data.Generator;
using ZZMI_Hub.Data.Generator.Git;
using ZZMI_Hub.Output;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Commands;

internal sealed class GenerateDataCommand : ICommand
{
	public string Name => "gen-data";

	public string Summary => "Generate fixer data from the asset repository's history (needs git)";

	public string Usage =>
		$"[--local <repo path> | --github <owner/repo>] [--local-lods <path> | --lods <owner/repo> | --no-lods] [-o <file>] [--json] [--cache <folder>] [--characters A,B] [--categories X,Y] [--no-geometry]"
		+ $"  (defaults --github {AssetSource.DefaultRepository} --lods {AssetSource.DefaultLodRepository})";

	public string GitHubBaseUrl { get; init; } = GitHubCheckout.DefaultBaseUrl;

	public FixerDataUsage? Limits { get; init; }

	public IReadOnlyCollection<string> KnownOptions { get; } = ["local", "github", "local-lods", "lods", "no-lods", "output", "json", "cache", "characters", "categories", "no-geometry"];

	public IReadOnlySet<string> ValuedOptions { get; } = new HashSet<string>(["output", "local", "github", "local-lods", "lods", "characters", "categories", "cache"]);

	public int Run(CommandArgs args)
	{
		var temporary = args.Option("cache") is null && !AppFolders.KeepsDownloads
			? Directory.CreateTempSubdirectory("zzmi-hub-clones").FullName
			: null;

		try
		{
			return Generate(args, args.Option("cache") ?? temporary);
		}
		finally
		{
			if (temporary is not null)
				Folders.DeleteTree(temporary);
		}
	}

	private int Generate(CommandArgs args, string? cache)
	{
		var output = args.Option("output") ?? Path.Combine(Directory.GetCurrentDirectory(), args.Flag("json") ? FixerDataStore.DebugFileName : FixerDataStore.DefaultFileName);
		var progress = new ConsoleProgress();

		var source = Source(args, cache);
		using var repository = Open(source, progress);
		if (repository is null)
			return 1;

		var watch = Stopwatch.StartNew();
		var options = Options(args);
		var database = FixerDataGenerator.Generate(repository, source.Label, options, progress);
		if (LodSource(args, cache) is { } lods)
		{
			using var lodRepository = Open(lods, progress);
			if (lodRepository is null)
				return 1;

			LodGenerator.Add(database, repository, lodRepository, lods.Label, options, progress);
		}

		if (database.Save(output) is { } usage)
			foreach (var message in usage.NearLimits(Limits))
				Terminal.Warning(Language.Current.Sentence(message));

		var splits = database.Characters.Sum(c => c.Transitions.Sum(t => t.Components.Count(x => x.IsSplit)));
		var seconds = watch.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture);
		var generated = Wording.Sentence(MessageCode.FixerDataGenerated, database.Characters.Count, output);
		var detail = Wording.Sentence(MessageCode.FixerDataGeneratedCliDetail, splits, seconds);
		Terminal.Line($"{generated} {detail}", ConsoleColor.Green);
		return 0;
	}

	private static GitRepository? Open(AssetSource source, IProgress<string> progress)
	{
		try
		{
			return source.Open(progress);
		}
		catch (MessageException exception)
		{
			Terminal.Error(Language.Current.Sentence(exception.Payload));
			return null;
		}
	}

	private static GeneratorOptions Options(CommandArgs args) => new()
	{
		Characters = args.List("characters") is { Count: > 0 } characters ? characters : null,
		Categories = args.List("categories") is { Count: > 0 } categories ? categories : new GeneratorOptions().Categories,
		MatchGeometry = !args.Flag("no-geometry"),
	};

	private AssetSource? LodSource(CommandArgs args, string? cache) =>
		args.Flag("no-lods") ? null
		: args.Option("local-lods") is { } local ? new AssetSource.Local(local)
		: new AssetSource.GitHub(args.Option("lods") ?? AssetSource.DefaultLodRepository, cache, GitHubBaseUrl);

	private AssetSource Source(CommandArgs args, string? cache) => args.Option("local") is { } local
		? new AssetSource.Local(local)
		: GitHubAssets(args.Option("github") ?? AssetSource.DefaultRepository, cache);

	private AssetSource.GitHub GitHubAssets(string repository, string? cache) =>
		new(repository, cache, GitHubBaseUrl, AssetSource.BranchOf(repository));
}
