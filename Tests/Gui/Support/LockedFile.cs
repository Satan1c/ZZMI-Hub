namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class LockedFile : IDisposable
{
	private readonly Action _release;

	public LockedFile(string path)
	{
		if (OperatingSystem.IsWindows())
		{
			_release = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None).Dispose;
			return;
		}

		_release = Permissions.Limit(path, UnixFileMode.None);
	}

	public void Dispose() => _release();
}
