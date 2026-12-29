using System.Runtime.InteropServices;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Xxmi;

public readonly record struct Platform(string Os, string Arch)
{
	public const string Windows = "windows";
	public const string Linux = "linux";
	public const string MacOs = "macos";

	public bool IsWindows => Os == Windows;

	public string ServerName => "xxmi-lsp" + ExeSuffix;

	public string CliName => "xxmi" + ExeSuffix;

	private string ExeSuffix => IsWindows ? ".exe" : "";

	public static Platform Current() => Of(CurrentOs(), RuntimeInformation.OSArchitecture);

	public static Platform Of(string os, Architecture architecture) => new(os, architecture.ToString().ToLowerInvariant());

	public static string VsixName(string version) => $"xxmi-lang-{version}.vsix";

	public string ZipName(string version) => Arch is "x64" or "arm64"
		? $"xxmi-{version}-{Os}-{Arch}.zip"
		: throw new MessageException(MessageCode.LspNoProcessorBuild, Arch);

	public string InstallFolder(string home, string localAppData) => IsWindows
		? Path.Combine(localAppData, "Programs", "xxmi")
		: Path.Combine(home, ".local", "bin");

	private static string CurrentOs() =>
		OperatingSystem.IsWindows() ? Windows
		: OperatingSystem.IsLinux() ? Linux
		: OperatingSystem.IsMacOS() ? MacOs
		: throw new MessageException(MessageCode.LspNoOsBuild);
}
