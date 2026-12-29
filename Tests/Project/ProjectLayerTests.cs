namespace ZZMI_Hub.Tests.Project;

[Trait("Area", "Project")]
public sealed class ProjectLayerTests
{
	private const string SharedTools = "Tools/Shared";

	private static readonly string[][] Layers =
	[
		["Core", "Text"],
		["Data"],
		["Tools"],
		["Host"],
		["Gui", "Native", "ZZMI-Hub"],
		["Tests"],
	];

	private static readonly Dictionary<string, string[]> ExtraToolReferences = new()
	{
		["Tools/SlotFix"] = ["Core/Textures", "Data/Glow"],
	};

	[Fact]
	public void A_project_references_only_its_own_layer_or_a_lower_one()
	{
		var upward = SourceTree.Projects.SelectMany(project => project.References
			.Where(reference => LayerOf(reference) > LayerOf(project.Folder))
			.Select(reference => $"{project.Folder} -> {reference}"));

		Assert.Empty(upward);
	}

	[Fact]
	public void A_tool_references_only_the_shared_tool_code()
	{
		var tools = SourceTree.Projects.Where(project => project.Folder.StartsWith("Tools/", StringComparison.Ordinal) && project.Folder != SharedTools);

		var others = tools.SelectMany(tool => tool.References
			.Except([SharedTools, .. ExtraToolReferences.GetValueOrDefault(tool.Folder, [])])
			.Select(reference => $"{tool.Folder} -> {reference}"));

		Assert.Empty(others);
	}

	private static int LayerOf(string folder)
	{
		var layer = Array.FindIndex(Layers, folders => folders.Contains(folder.Split('/')[0]));

		return layer >= 0 ? layer : throw new InvalidOperationException($"{folder} is in no layer: add its first folder to the list.");
	}
}
