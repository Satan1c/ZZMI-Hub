using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ZZMI_Hub.Tests.Project;

[Trait("Area", "Project")]
public sealed partial class NativeBuildTests
{
	[Fact]
	public void Every_project_outside_the_tests_is_checked_for_native_builds()
	{
		var shared = new ProjectFile("", XDocument.Load(SourceTree.PathOf("Directory.Build.props")));
		var notChecked = SourceTree.Projects.Where(project => !project.Folder.StartsWith("Tests", StringComparison.Ordinal))
			.Where(project => (project.Property("IsAotCompatible") ?? shared.Property("IsAotCompatible")) != "true")
			.Select(project => project.Folder);

		Assert.Empty(notChecked);
	}

	[Theory]
	[InlineData("ZZMI-Hub")]
	[InlineData("Gui/Desktop")]
	[InlineData("Native")]
	public void Each_program_is_published_as_native_code(string folder) =>
		Assert.Equal("true", SourceTree.Projects.Single(project => project.Folder == folder).Property("PublishAot"));

	[Fact]
	public void The_native_library_exports_what_its_header_declares()
	{
		var declared = FunctionRegex().Matches(File.ReadAllText(SourceTree.PathOf("Native/include/zzmi_hub.h"))).Select(match => match.Groups[1].Value);

		var exported = Assembly.Load("zzmi_hub").GetExportedTypes()
			.SelectMany(type => type.GetMethods())
			.Select(method => method.GetCustomAttribute<UnmanagedCallersOnlyAttribute>()?.EntryPoint)
			.OfType<string>();

		Assert.Equal(declared.Order(), exported.Order());
	}

	[GeneratedRegex(@"^\w+ \*?(zzmi_\w+)\(", RegexOptions.Multiline)]
	private static partial Regex FunctionRegex();
}
