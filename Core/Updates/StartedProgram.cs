using System.Diagnostics;
using ZZMI_Hub.Core.Files;

namespace ZZMI_Hub.Core.Updates;

public static class StartedProgram
{
	internal const string UpdateFormat = "N";
	private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

	private static readonly TimeSpan StaleAfter = TimeSpan.FromHours(1);

	public static void Confirm(ProgramFiles files, string? update)
	{
		if (Guid.TryParseExact(update, UpdateFormat, out _))
			Remove(files.Starting(update), AtomicFile.Delete);
	}

	public static void RemoveLeftovers(ProgramFiles files, string? update)
	{
		if (!HasLeftovers(files) || TakeLock(files, update) is not { } held)
			return;

		using (held)
			RemoveLeftovers(files);
	}

	private static bool HasLeftovers(ProgramFiles files) =>
		File.Exists(files.Download) || File.Exists(files.Old) || files.AllStarting().Any();

	private static FileStream? TakeLock(ProgramFiles files, string? update)
	{
		FileStream? held = null;

		var patience = update is null ? TimeSpan.Zero : Patience;

		try
		{
			Retry.WhileInUse(() => held = UpdateLock.Take(files), patience);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			Trace.TraceWarning($"Could not delete what updates left: {exception.Message}");
		}

		return held;
	}

	private static void RemoveLeftovers(ProgramFiles files)
	{
		foreach (var marker in files.AllStarting().Where(IsStale).ToArray())
			Remove(marker, AtomicFile.Delete);

		if (files.AllStarting().Any())
			return;

		Remove(files.Download, AtomicFile.Delete);
		Remove(files.Old, path => Retry.WhileInUse(() => AtomicFile.Delete(path), Patience));
	}

	private static bool IsStale(string marker) => (DateTime.UtcNow - File.GetLastWriteTimeUtc(marker)).Duration() > StaleAfter;

	private static void Remove(string path, Action<string> delete)
	{
		if (!File.Exists(path))
			return;

		try
		{
			delete(path);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			Trace.TraceWarning($"Could not delete {path}: {exception.Message}");
		}
	}
}
