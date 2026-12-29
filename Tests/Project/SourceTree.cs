using System.Xml.Linq;

namespace ZZMI_Hub.Tests.Project;

internal sealed record ProjectFile(string Folder, XDocument Content)
{
	public IEnumerable<string> References => Content.Descendants("ProjectReference")
		.Select(reference => SourceTree.FolderOf(System.IO.Path.Combine(SourceTree.PathOf(Folder), Unix((string)reference.Attribute("Include")!))));

	public string? Property(string name) => (string?)Content.Descendants(name).LastOrDefault();

	private static string Unix(string path) => path.Replace('\\', '/');
}

internal static class SourceTree
{
	private const string Solution = "ZZMI-Hub.slnx";

	public static readonly string Root = FindRoot();

	public static readonly IReadOnlyList<ProjectFile> Projects =
	[
		.. XDocument.Load(PathOf(Solution)).Descendants("Project")
			.Select(project => PathOf((string)project.Attribute("Path")!))
			.Select(file => new ProjectFile(FolderOf(file), XDocument.Load(file))),
	];

	public static string PathOf(string name) => Path.GetFullPath(Path.Combine(Root, name));

	public static string FolderOf(string projectFile) =>
		Path.GetRelativePath(Root, Path.GetDirectoryName(Path.GetFullPath(projectFile))!).Replace(Path.DirectorySeparatorChar, '/');

	private static string FindRoot()
	{
		var folder = new DirectoryInfo(AppContext.BaseDirectory);
		while (folder is not null && !File.Exists(Path.Combine(folder.FullName, Solution)))
			folder = folder.Parent;

		return folder?.FullName ?? throw new InvalidOperationException($"{Solution} is not above the tests.");
	}
}
