using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

namespace ZZMI_Hub.Tests.Gui.Support;

[SupportedOSPlatform("windows")]
internal static class AccessRules
{
	public static Action DenyWriting(string folder) => Deny(
		folder,
		Rule(FileSystemRights.CreateFiles | FileSystemRights.CreateDirectories | FileSystemRights.DeleteSubdirectoriesAndFiles),
		// Windows lets a user delete a file when either the folder or the file allows it.
		Rule(FileSystemRights.Delete, InheritanceFlags.ObjectInherit, PropagationFlags.InheritOnly));

	public static Action DenyListing(string folder) => Deny(folder, Rule(FileSystemRights.ListDirectory));

	private static Action Deny(string path, params FileSystemAccessRule[] rules)
	{
		BackupPrivileges.TurnOff();

		var folder = new DirectoryInfo(path);
		var access = folder.GetAccessControl();

		foreach (var rule in rules)
			access.AddAccessRule(rule);
		folder.SetAccessControl(access);

		return () =>
		{
			foreach (var rule in rules)
				access.RemoveAccessRuleSpecific(rule);
			folder.SetAccessControl(access);
		};
	}

	private static FileSystemAccessRule Rule(
		FileSystemRights rights, InheritanceFlags inheritance = InheritanceFlags.None, PropagationFlags propagation = PropagationFlags.None) =>
		new(WindowsIdentity.GetCurrent().User!, rights, inheritance, propagation, AccessControlType.Deny);
}
