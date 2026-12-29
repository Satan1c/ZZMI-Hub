namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class UnlistableFolder(string path) : IDisposable
{
	private readonly Action _release = OperatingSystem.IsWindows()
		? AccessRules.DenyListing(path)
		: Permissions.LimitFolder(path, UnixFileMode.None);

	public void Dispose() => _release();
}
