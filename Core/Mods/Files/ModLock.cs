using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Files;

public sealed class ModLock : IDisposable
{
	private static readonly int Taken = OperatingSystem.IsWindows() ? unchecked((int)0x80070020) : OperatingSystem.IsMacOS() ? 35 : 11;

	private static readonly Lock Gate = new();
	private static FileStream? _held;
	private static int _users;

	private bool _released;

	private ModLock(Message? failure) => Failure = failure;

	public Message? Failure { get; }

	public static ModLock Take()
	{
		lock (Gate)
		{
			var failure = _held is null ? Hold(AppFolders.ModLock) : null;
			_users++;

			return new ModLock(failure);
		}
	}

	public void Dispose()
	{
		lock (Gate)
		{
			if (_released)
				return;

			_released = true;
			if (--_users > 0)
				return;

			_held?.Dispose();
			_held = null;
		}
	}

	private static Message? Hold(string path)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			_held = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

			return null;
		}
		// .NET passes on the system error: ERROR_SHARING_VIOLATION on Windows, EWOULDBLOCK elsewhere.
		catch (IOException exception) when (exception.HResult == Taken)
		{
			throw new MessageException(MessageCode.ModsBeingChanged);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return Message.Of(MessageCode.ModLockUnusable, path).Because(Message.From(exception));
		}
	}
}
