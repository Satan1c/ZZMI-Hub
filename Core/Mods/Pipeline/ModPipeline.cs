using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;

namespace ZZMI_Hub.Core.Mods.Pipeline;

public sealed record CommitOptions
{
	public bool DryRun { get; init; }

	public bool Backup { get; init; } = true;

	public bool RefreshBackups { get; init; }
}

public sealed record PipelineResult(IReadOnlyList<ModContext> Mods, IReadOnlyList<string> Written, IReadOnlyList<string> BackedUp, bool DryRun);

public static class ModPipeline
{
	private const string BackupStep = "backup";

	public static IEnumerable<ModContext> Then(this IEnumerable<ModContext> mods, IModStep step) =>
		mods.Select(mod => Run(step, mod));

	public static ModRun Through(this IReadOnlyList<ModContext> mods, IReadOnlyList<IModStep> steps) => new(mods, all => InOrder(steps, all));

	private static IEnumerable<ModContext> InOrder(IReadOnlyList<IModStep> steps, IReadOnlyList<ModContext> mods)
	{
		var leading = steps.TakeWhile(step => !step.NeedsOtherMods).ToList();
		if (mods.Count == 0 || leading.Count == 0)
			return steps.Aggregate((IEnumerable<ModContext>)mods, (all, step) => all.Then(step));

		mods[0].Files.SetOrder(steps);
		var ahead = RunAhead.Try(mods, largestGroup: 1, mod => RunAll(leading, mod));

		return mods.Select(mod => AtItsTurn(mod, ahead.Remove(mod, out var attempt) ? attempt : null, steps, leading.Count));
	}

	private static ModContext RunAll(IEnumerable<IModStep> steps, ModContext mod)
	{
		foreach (var step in steps)
			Apply(step, mod);

		return mod;
	}

	private static ModContext AtItsTurn(ModContext mod, ModContext? ahead, IReadOnlyList<IModStep> steps, int leading)
	{
		var loaded = mod.Namespace;
		var done = ahead is not null && mod.TryTakeOver(ahead) ? leading : 0;

		foreach (var step in steps.Skip(done))
			Run(step, mod);

		if (mod.Namespace is { } space && !space.Equals(loaded, StringComparison.OrdinalIgnoreCase))
			mod.Workspace.NoteAddedNamespace(space);

		return mod;
	}

	public static PipelineResult Commit(this ModRun run, CommitOptions? options = null)
	{
		options ??= new CommitOptions();
		var backups = new BackupStore(options.Backup && options.RefreshBackups) { KeepsOriginals = options.Backup };
		var processed = SavableRun.Of(run, options.DryRun ? null : backups);
		if (processed.Count == 0)
			return new PipelineResult(processed, [], [], options.DryRun);

		var workspace = processed[0].Workspace;
		var authors = workspace.Files.ChangedBy();
		DemoteUnwritten(processed, authors);

		if (options.DryRun)
			return new PipelineResult(processed, workspace.Files.Changed, [], DryRun: true);

		var written = workspace.Files.Commit(backups);

		foreach (var failure in backups.Failures)
			ReportBackupFailure(processed, authors, failure);

		return new PipelineResult(processed, written, backups.Saved, DryRun: false);
	}

	private static void DemoteUnwritten(List<ModContext> mods, IReadOnlySet<string> authors)
	{
		foreach (var mod in mods)
		{
			if (!IsAuthor(mod, authors))
				mod.Report.DemoteChanges();
		}
	}

	private static void ReportBackupFailure(List<ModContext> mods, IReadOnlySet<string> authors, Message failure) =>
		mods.First(mod => IsAuthor(mod, authors)).Report.Add(ReportLevel.Warning, BackupStep, failure);

	private static bool IsAuthor(ModContext mod, IReadOnlySet<string> authors) => authors.Contains(Path.GetFullPath(mod.IniPath));

	private static ModContext Run(IModStep step, ModContext mod)
	{
		if (!mod.IsWritten)
			return mod;

		try
		{
			Apply(step, mod);
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			mod.Report.Add(ReportLevel.Error, step.Name, Message.Describing(exception));
			mod.Abandon(step.Name);
		}

		return mod;
	}

	private static void Apply(IModStep step, ModContext mod) => mod.Files.InStep(step, mod.IniPath, () => step.Apply(mod));
}
