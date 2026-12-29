using System.Runtime.CompilerServices;
using ZZMI_Hub.Core.Files;

namespace ZZMI_Hub.Tests.App;

internal static class AppHome
{
	private const string DeadProxy = "http://127.0.0.1:9";
	private static readonly TempFolder Home = new();

	[ModuleInitializer]
	internal static void Isolate()
	{
		foreach (var name in (string[])[AppFolders.HomeVariable, "HOME", "XDG_DATA_HOME", "XDG_CONFIG_HOME", "APPDATA"])
			Environment.SetEnvironmentVariable(name, Home.Path);

		AppDomain.CurrentDomain.ProcessExit += (_, _) => Home.Dispose();
	}

	[ModuleInitializer]
	internal static void BlockNetwork()
	{
		foreach (var name in Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(n => n.StartsWith("GIT_", StringComparison.Ordinal)))
			Environment.SetEnvironmentVariable(name, null);

		foreach (var (name, value) in Offline)
			Environment.SetEnvironmentVariable(name, value);
	}

	private static Dictionary<string, string?> Offline => new()
	{
		["GIT_CONFIG_COUNT"] = "1",
		["GIT_CONFIG_KEY_0"] = "url.file:///zzmi-hub-no-network/.insteadOf",
		["GIT_CONFIG_VALUE_0"] = "https://github.com/",
		["GIT_TERMINAL_PROMPT"] = "0",
		["GCM_INTERACTIVE"] = "never",
		["HTTPS_PROXY"] = DeadProxy,
		["https_proxy"] = DeadProxy,
		["NO_PROXY"] = null,
		["no_proxy"] = null,
	};
}
