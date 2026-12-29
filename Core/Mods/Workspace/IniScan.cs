using System.IO.Enumeration;

namespace ZZMI_Hub.Core.Mods.Workspace;

internal sealed class IniScan(string root) : FileSystemEnumerator<string>(root, Options)
{
	private static readonly EnumerationOptions Options = new()
	{
		RecurseSubdirectories = true,
		IgnoreInaccessible = true,
		AttributesToSkip = 0,
	};

	private readonly HashSet<string> _unopened = [Path.TrimEndingDirectorySeparator(Path.GetFullPath(root))];

	public IReadOnlyCollection<string> Unopened => _unopened;

	protected override bool ShouldIncludeEntry(ref FileSystemEntry entry) =>
		!entry.IsDirectory && entry.FileName.EndsWith(".ini", StringComparison.OrdinalIgnoreCase);

	protected override string TransformEntry(ref FileSystemEntry entry) => entry.ToSpecifiedFullPath();

	protected override bool ShouldRecurseIntoEntry(ref FileSystemEntry entry) => _unopened.Add(entry.ToFullPath());

	protected override void OnDirectoryFinished(ReadOnlySpan<char> directory) => _unopened.Remove(directory.ToString());
}
