using System.Runtime.Versioning;

namespace ZZMI_Hub.Tests.Gui.Support;

internal static class Permissions
{
	public const string DoNotStop = "Folder permissions do not stop this user.";

	[UnsupportedOSPlatform("windows")]
	public static Action Limit(string path, UnixFileMode allowed)
	{
		var mode = File.GetUnixFileMode(path);
		File.SetUnixFileMode(path, allowed);

		return () => File.SetUnixFileMode(path, mode);
	}

	[UnsupportedOSPlatform("windows")]
	public static Action LimitFolder(string path, UnixFileMode allowed)
	{
		Assert.SkipWhen(Environment.IsPrivilegedProcess, DoNotStop);

		return Limit(path, allowed);
	}
}
