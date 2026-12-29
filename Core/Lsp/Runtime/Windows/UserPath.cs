using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;
using Microsoft.Win32;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Runtime.Windows;

[ExcludeFromCodeCoverage]
[SupportedOSPlatform("windows")]
internal static class UserPath
{
	public static bool Add(string folder)
	{
		using var key = Registry.CurrentUser.OpenSubKey("Environment", writable: true)
			?? throw new MessageException(MessageCode.LspRegistryMissing);
		var current = key.GetValue("Path", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
		if (PathVariable.WithFolder(current, folder) is not { } merged)
			return false;

		key.SetValue("Path", merged, current is null ? RegistryValueKind.ExpandString : key.GetValueKind("Path"));

		return true;
	}
}
