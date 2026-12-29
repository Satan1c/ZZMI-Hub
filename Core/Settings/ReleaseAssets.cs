namespace ZZMI_Hub.Core.Settings;

public readonly record struct ReleaseSource(Uri Record, string? Version);

public static class ReleaseAssets
{
	public const string DefaultRepository = "Satan1c/ZZMI-Hub";

	public static Uri LatestRecord(string repository) => new($"https://api.github.com/repos/{repository}/releases/latest");

	public static ReleaseSource Tagged(string repository, string version) =>
		new(new($"https://api.github.com/repos/{repository}/releases/tags/v{version}"), $"v{version}");

	public static IReadOnlyList<ReleaseSource> Sources(string repository, string version) =>
	[
		Tagged(repository, version),
		new(LatestRecord(repository), null),
	];
}
