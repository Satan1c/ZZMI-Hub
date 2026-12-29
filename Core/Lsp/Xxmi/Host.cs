using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Lsp.Runtime.Windows;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Core.Lsp.Xxmi;

public sealed record XxmiHost(Platform Platform, string Home, string LocalAppData, string CacheFolder)
{
	public string InstallFolder => Platform.InstallFolder(Home, LocalAppData);

	public string ServerPath => Path.Combine(InstallFolder, Platform.ServerName);

	internal SettingsStore Settings { get; init; } = SettingsStore.Default;

	internal ProcessRun Run { get; init; } = ToolProcess.Run;

	internal ProcessTalk Talk { get; init; } = ToolProcess.Talk;

	internal Func<string, string?> FindExecutable { get; init; } = ExecutableLookup.Find;

	internal Func<XxmiHost, Message?> EnsureOnPath { get; init; } = PathSetup.Ensure;

	internal Func<string, string?> Variable { get; init; } = Environment.GetEnvironmentVariable;

	internal string SystemRoot { get; init; } = "/";

	internal IRegisteredPrograms Registered { get; init; } = new RegisteredPrograms();

	internal string AppData => Variable("APPDATA") is { Length: > 0 } folder ? folder : Path.Combine(Home, "AppData", "Roaming");

	public static XxmiHost Current() => new(
		Platform.Current(),
		Environment.GetEnvironmentVariable("HOME") is { Length: > 0 } home
			? home
			: Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
		Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
		Path.Combine(AppFolders.Cache, "xxmi-lang"));
}
