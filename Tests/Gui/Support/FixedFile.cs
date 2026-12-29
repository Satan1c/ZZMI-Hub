namespace ZZMI_Hub.Tests.Gui.Support;

internal static class FixedFile
{
	public static IDisposable Hold(string path) =>
		OperatingSystem.IsWindows() ? new LockedFile(path) : new ReadOnlyFolder(Path.GetDirectoryName(path)!);
}
