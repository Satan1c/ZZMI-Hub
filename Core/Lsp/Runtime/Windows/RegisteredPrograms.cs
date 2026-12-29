using System.Diagnostics.CodeAnalysis;
using Microsoft.Win32;

namespace ZZMI_Hub.Core.Lsp.Runtime.Windows;

[ExcludeFromCodeCoverage]
internal sealed class RegisteredPrograms : IRegisteredPrograms
{
	public string? PathOf(string program)
	{
		if (!OperatingSystem.IsWindows())
			return null;

		using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + program);

		return (key?.GetValue(null) as string)?.Trim('"');
	}
}
