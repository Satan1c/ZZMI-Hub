using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Updates;

public sealed class ProgramSwap : IDisposable
{
	private static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);

	private readonly ProgramFiles _files;
	private readonly FileStream _lock;

	private ProgramSwap(ProgramFiles files, FileStream held) => (_files, _lock) = (files, held);

	public string Update { get; } = Guid.NewGuid().ToString(StartedProgram.UpdateFormat);

	public string Starting => _files.Starting(Update);

	public static ProgramSwap Begin(ProgramFiles files)
	{
		var held = TakeLock(files);

		try
		{
			KeepUnconfirmed(files);

			return new ProgramSwap(files, held);
		}
		catch
		{
			held.Dispose();
			throw;
		}
	}

	public void Install()
	{
		AllowStarting();
		AtomicFile.Delete(_files.Old);
		File.WriteAllBytes(Starting, []);

		KeepOld();
		MoveIn();
	}

	public void PutBack()
	{
		try
		{
			Retry.WhileInUse(() => AtomicFile.Replace(_files.Old, _files.Program), Patience);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			throw new MessageException(Message.Of(MessageCode.UpdateNotPutBack, _files.Old, _files.Program).Because(Message.From(exception)));
		}

		// Last, because this file keeps every other copy from deleting the old program.
		AtomicFile.Discard(Starting);
	}

	public void Dispose() => _lock.Dispose();

	private static FileStream TakeLock(ProgramFiles files)
	{
		try
		{
			return UpdateLock.Take(files);
		}
		catch (IOException exception)
		{
			throw new MessageException(Message.Of(MessageCode.UpdateInProgress, files.Program).Because(Message.From(exception)));
		}
		catch (UnauthorizedAccessException exception) when (File.Exists(files.Lock))
		{
			throw new MessageException(Message.Of(MessageCode.UpdateLockUnusable, files.Lock).Because(Message.From(exception)));
		}
	}

	private static void KeepUnconfirmed(ProgramFiles files)
	{
		if (files.AllStarting().Any())
			throw new MessageException(MessageCode.UpdateUnfinished, files.Old, files.Program);
	}

	private void AllowStarting()
	{
		if (!OperatingSystem.IsWindows())
			File.SetUnixFileMode(_files.Download, File.GetUnixFileMode(_files.Program) | UnixFileMode.UserExecute);
	}

	private void KeepOld()
	{
		try
		{
			File.Move(_files.Program, _files.Old);
		}
		catch
		{
			AtomicFile.Discard(Starting);
			throw;
		}
	}

	private void MoveIn()
	{
		try
		{
			Retry.WhileInUse(() => File.Move(_files.Download, _files.Program), Patience);
		}
		catch
		{
			PutBack();
			throw;
		}
	}
}
