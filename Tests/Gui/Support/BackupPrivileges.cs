using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Principal;

namespace ZZMI_Hub.Tests.Gui.Support;

[SupportedOSPlatform("windows")]
internal static class BackupPrivileges
{
	private static readonly string[] Names = ["SeBackupPrivilege", "SeRestorePrivilege"];

	public static void TurnOff()
	{
		using var user = WindowsIdentity.GetCurrent(TokenAccessLevels.AdjustPrivileges | TokenAccessLevels.Query);

		foreach (var name in Names)
		{
			if (!LookupPrivilegeValue(null, name, out var id))
				throw new Win32Exception();

			var off = new TokenPrivilege(Count: 1, id, Attributes: 0);
			if (!AdjustTokenPrivileges(user.AccessToken, disableAll: false, in off, 0, 0, 0))
				throw new Win32Exception();
		}
	}

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool LookupPrivilegeValue(string? system, string name, out long id);

	[DllImport("advapi32.dll", SetLastError = true)]
	private static extern bool AdjustTokenPrivileges(
		SafeHandle token, bool disableAll, in TokenPrivilege state, uint previousLength, nint previous, nint neededLength);

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	private readonly record struct TokenPrivilege(uint Count, long Id, uint Attributes);
}
