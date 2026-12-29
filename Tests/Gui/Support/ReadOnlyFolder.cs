namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class ReadOnlyFolder(string path) : IDisposable
{
	private readonly Action _release = OperatingSystem.IsWindows()
		? AccessRules.DenyWriting(path)
		: Permissions.LimitFolder(path, UnixFileMode.UserRead | UnixFileMode.UserExecute);

	public void Dispose() => _release();
}
