using System.Runtime.Versioning;
using System.Security;
using ZZMI_Hub.Core.Lsp.Runtime.Windows;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Runtime;

internal static class PathSetup
{
	public static Message? Ensure(XxmiHost host)
	{
		if (!host.Platform.IsWindows)
			return PathVariable.Contains(Environment.GetEnvironmentVariable("PATH"), host.InstallFolder, windows: false)
				? null
				: Message.Of(MessageCode.LspPathNotSet, host.InstallFolder);

		return OperatingSystem.IsWindows() ? RegisterWindows(host.InstallFolder) : null;
	}

	[SupportedOSPlatform("windows")]
	private static Message? RegisterWindows(string folder) => Register(folder, UserPath.Add);

	internal static Message? Register(string folder, Func<string, bool> add)
	{
		try
		{
			return add(folder)
				? Message.Of(MessageCode.LspPathAdded, folder)
				: null;
		}
		catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException or MessageException)
		{
			return Message.Of(MessageCode.LspPathNotAdded, folder).Because(Message.From(exception));
		}
	}
}
