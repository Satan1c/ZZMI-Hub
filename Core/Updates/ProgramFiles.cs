namespace ZZMI_Hub.Core.Updates;

public readonly record struct ProgramFiles(string Program)
{
	public string Folder => Path.GetDirectoryName(Program)!;

	public string Old => Program + ".old";

	public string Download => Program + ".new";

	public string Lock => Path.Combine(Folder, $".{Path.GetFileName(Program)}.update-lock");

	private string StartingPrefix => Program + ".starting-";

	public string Starting(string update) => StartingPrefix + update;

	public IEnumerable<string> AllStarting()
	{
		var prefix = StartingPrefix;

		return Directory.EnumerateFiles(Folder).Where(path => path.StartsWith(prefix, StringComparison.Ordinal));
	}
}
