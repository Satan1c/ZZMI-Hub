using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Host;

public sealed record RunRequest
{
	public required string Path { get; init; }

	public required IReadOnlyList<ITool> Tools { get; init; }

	public ToolSettings Settings { get; init; } = new();

	public bool DryRun { get; init; }

	public bool Backup { get; init; } = true;

	public bool RefreshBackups { get; init; }

	public bool IncludeDisabled { get; init; }

	public IReadOnlyCollection<string>? Mods { get; init; }

	public string? DataPath { get; init; }

	public int? Workers { get; init; }
}

public sealed record RunResult(PipelineResult? Result, Message? Error, bool ReadOnly, IReadOnlyList<Message> Notes);

public sealed record RestoreResult(string Root, RestoreOutcome Outcome, Message? LockFailure = null)
{
	public IReadOnlyList<string> Restored => Outcome.Restored;

	public bool IsComplete => Outcome.IsComplete;

	public bool FoundNothing => Restored.Count == 0 && IsComplete && Outcome.UnlistedBackups == 0;

	public IEnumerable<Message> Warnings() =>
	[
		.. new[] { LockFailure, Outcome.InstallationFailure }.OfType<Message>(),
		.. Outcome.Unread,
		.. Outcome.Left.Select(left => Message.Of(left.Reason, Relative(left.Path)) with { Cause = left.Cause }),
		.. Outcome.Rejected.Select(rejected => Message.Of(MessageCode.RestoreEntryRejected, rejected.Entry, Relative(rejected.List))),
		.. UnlistedBackups(),
	];

	public IEnumerable<Message> Summary()
	{
		var removed = Restored.Count(path => !File.Exists(path));
		var restored = Restored.Count - removed;

		if (restored > 0)
			yield return Message.Of(MessageCode.FilesRestored, restored, Root);

		if (removed > 0)
			yield return Message.Of(MessageCode.FilesRemoved, removed, Root);
	}

	private IEnumerable<Message> UnlistedBackups()
	{
		if (Outcome.UnlistedBackups > 0)
			yield return Message.Of(Restored.Count == 0 ? MessageCode.NothingRestored : MessageCode.BackupsUnlisted, Outcome.UnlistedBackups, Root);
	}

	private string Relative(string path) => Path.GetRelativePath(Root, path);
}

public static class ToolRunner
{
	public static RunResult Run(RunRequest request)
	{
		var notes = new List<Message>();
		var readOnly = request.Tools.All(t => !t.ChangesFiles);
		var dryRun = readOnly || request.DryRun;

		if (!File.Exists(request.Path) && !Directory.Exists(request.Path))
			return new RunResult(null, Message.Of(MessageCode.PathMissing, request.Path), readOnly, notes);

		var services = new ToolServices().Add(() => LoadData(request.DataPath, notes)).Add(new RunChain([.. request.Tools.Select(t => t.Id)]));
		IReadOnlyList<IModStep> steps;
		ModLock? modLock;
		try
		{
			steps = ToolCatalog.Steps(request.Tools, services, request.Settings);
			modLock = dryRun ? null : ModLock.Take();
		}
		catch (MessageException exception)
		{
			return new RunResult(null, exception.Payload, readOnly, notes);
		}

		using var held = modLock;
		if (held?.Failure is { } failure)
			notes.Add(failure);

		var result = ModSelection.Choose(ModWorkspace.Open(request.Path, request.IncludeDisabled, request.Workers), request.Mods, notes)
			.Through(steps)
			.Commit(new CommitOptions { DryRun = dryRun, Backup = request.Backup, RefreshBackups = request.RefreshBackups });

		notes.AddRange(UnreadIn(result).Except(notes));

		return new RunResult(result, null, readOnly, notes);
	}

	public static RestoreResult Restore(string path)
	{
		var root = File.Exists(path) ? Path.GetDirectoryName(Path.GetFullPath(path))! : Path.GetFullPath(path);

		using var modLock = ModLock.Take();

		return new RestoreResult(root, BackupRestore.All(root), modLock.Failure);
	}

	private static IEnumerable<Message> UnreadIn(PipelineResult result) =>
		result.Mods is [var mod, ..] ? [.. ModSelection.LeftOut(mod.Workspace), .. mod.Workspace.UnreadElsewhere] : [];

	private static FixerIndex LoadData(string? path, List<Message> notes)
	{
		var (index, description) = FixerDataSource.Load(path);
		notes.Add(description);
		return index;
	}
}
