using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;

namespace ZZMI_Hub.Core.Mods.Pipeline;

internal sealed class SavableRun
{
	private sealed record HeldBackMod(string Cause, Message Reason, ModTies Ties);

	private const string Step = "save";
	private static readonly object SaveStep = new();

	private readonly BackupStore? _backups;
	private readonly Dictionary<string, HeldBackMod> _heldBack = new(ModFiles.PathComparer);

	private SavableRun(BackupStore? backups) => _backups = backups;

	public static List<ModContext> Of(ModRun run, BackupStore? backups)
	{
		var savable = new SavableRun(backups);
		var mods = run.Steps(run.Mods).ToList();

		while (mods.Count > 0 && savable.HoldsBackMore(mods))
		{
			run = savable.StartedAnew(run);
			mods = [.. run.Steps(run.Mods)];
		}

		return mods;
	}

	private bool HoldsBackMore(List<ModContext> mods)
	{
		var known = _heldBack.Count;
		List<(ModContext Mod, Message Reason)> unsavable = [.. StageInis(mods), .. Unwritable(mods), .. EditingUnwritten(mods)];
		if (unsavable.Count == 0 && known == 0)
			return false;

		var changed = mods[0].Files.ChangedPerAuthor();

		foreach (var (mod, reason) in unsavable)
			_heldBack.TryAdd(mod.IniPath, new HeldBackMod(mod.Name, reason, ModTies.Of(mod, changed[mod.IniPath])));

		HoldBackSharing(mods, changed);

		return _heldBack.Count > known;
	}

	private static List<(ModContext Mod, Message Reason)> StageInis(List<ModContext> mods)
	{
		var refused = new List<(ModContext, Message)>();

		foreach (var mod in mods.Where(mod => mod is { IniChanged: true, IsWritten: true }))
		{
			try
			{
				mod.Files.InStep(SaveStep, mod.IniPath, () => mod.Files.Write(mod.IniPath, mod.Ini.ToBytes(mod.IniWriting)));
			}
			catch (MessageException refusal)
			{
				refused.Add((mod, refusal.Payload));
			}
		}

		return refused;
	}

	private IEnumerable<(ModContext Mod, Message Reason)> Unwritable(List<ModContext> mods)
	{
		if (_backups is null)
			yield break;

		var files = mods[0].Files;
		var changed = files.ChangedPerAuthor();
		var obstacles = new WriteObstacles(files, _backups);
		_backups.HoldBack([.. files.Changed.Select(files.BackedUpAs)], files);

		foreach (var mod in mods)
		{
			if (changed[mod.IniPath].Select(obstacles.At).FirstOrDefault(found => found is not null) is { } obstacle)
				yield return (mod, obstacle);
		}
	}

	private IEnumerable<(ModContext Mod, Message Reason)> EditingUnwritten(List<ModContext> mods)
	{
		foreach (var other in mods[0].Workspace.Mods.Where(other => other.EditedInVainBy.Count > 0))
		{
			var canBeChosen = !other.Skipped && !_heldBack.ContainsKey(other.IniPath);
			var reason = Message.Of(canBeChosen ? MessageCode.ModChangesUnchosen : MessageCode.ModSharesWithHeldBack, other.Name);

			foreach (var mod in mods.Where(mod => mod.IsWritten && other.EditedInVainBy.Contains(mod.IniPath)))
				yield return (mod, reason);
		}
	}

	private void HoldBackSharing(List<ModContext> mods, ILookup<string, string> changed)
	{
		var others = mods.Where(mod => changed.Contains(mod.IniPath) && !_heldBack.ContainsKey(mod.IniPath))
			.Select(mod => (mod.IniPath, Ties: ModTies.Of(mod, changed[mod.IniPath])))
			.ToList();
		var reached = new Queue<HeldBackMod>(_heldBack.Values);

		while (reached.TryDequeue(out var left))
		{
			foreach (var (ini, ties) in others.Where(other => !_heldBack.ContainsKey(other.IniPath) && other.Ties.Share(left.Ties)))
			{
				_heldBack[ini] = new HeldBackMod(left.Cause, Message.Of(MessageCode.ModSharesWithHeldBack, left.Cause), ties);
				reached.Enqueue(_heldBack[ini]);
			}
		}
	}

	private ModRun StartedAnew(ModRun run)
	{
		var (mods, steps) = run;
		var chosen = mods.Select(mod => mod.IniPath).ToHashSet();
		var workspace = mods[0].Workspace.Reopen();

		foreach (var mod in workspace.Mods)
		{
			mod.Chosen = chosen.Contains(mod.IniPath);

			if (_heldBack.GetValueOrDefault(mod.IniPath) is { } held)
				mod.HoldBack(Step, held.Reason);
		}

		return new ModRun([.. workspace.Mods.Where(mod => chosen.Contains(mod.IniPath))], steps);
	}
}
