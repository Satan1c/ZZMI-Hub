namespace ZZMI_Hub.Core.Lsp.Runtime;

internal static class ExecutableLookup
{
	private static readonly string[] WindowsSuffixes = [".cmd", ".exe", ".bat"];

	public static string? Find(string name) =>
		Find(name, Environment.GetEnvironmentVariable("PATH"), OperatingSystem.IsWindows());

	public static string? Find(string name, string? path, bool windows)
	{
		string[] candidates = windows ? [.. WindowsSuffixes.Select(suffix => name + suffix)] : [name];

		return (path ?? "")
			.Split(windows ? ';' : ':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.SelectMany(folder => candidates.Select(candidate => Path.Combine(folder, candidate)))
			.FirstOrDefault(File.Exists);
	}
}
