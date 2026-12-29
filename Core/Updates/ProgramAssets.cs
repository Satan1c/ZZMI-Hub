using System.Collections.Frozen;

namespace ZZMI_Hub.Core.Updates;

public static class ProgramAssets
{
	private static readonly FrozenDictionary<string, string> Names = new Dictionary<string, string>
	{
		["win-x64"] = "ZZMI-Hub-GUI-win-x64.exe",
		["linux-x64"] = "ZZMI-Hub-GUI-linux-x64",
		["osx-x64"] = "ZZMI-Hub-GUI-macos-x64",
		["osx-arm64"] = "ZZMI-Hub-GUI-macos-arm64",
	}.ToFrozenDictionary(EqualityComparer<string>.Default);

	public static string? For(string runtime) => Names.GetValueOrDefault(runtime);
}
