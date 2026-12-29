namespace ZZMI_Hub.Tests.Game.Evaluation;

internal sealed record ModSection(string Name, string Space, string Folder, IReadOnlyList<string> Lines)
{
	public string? Setting(string key) =>
		Lines.Select(l => l.Split('=', 2, StringSplitOptions.TrimEntries))
			.FirstOrDefault(l => l.Length == 2 && l[0].Equals(key, StringComparison.OrdinalIgnoreCase))?[1];
}
