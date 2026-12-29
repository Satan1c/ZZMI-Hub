using System.Reflection;

namespace ZZMI_Hub.Tests.Cases;

internal static class ModCases
{
	private const string AreaTrait = "Area";

	public static readonly string Folder = typeof(ModCases).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "CaseFolder").Value!;

	public static IEnumerable<TheoryDataRow<string>> All() => Named(_ => true);

	public static IEnumerable<TheoryDataRow<string>> Under(CaseRule rule) => Named(name => !CaseSettings.Read(Path.Combine(Folder, name)).OptOut.ContainsKey(rule));

	public static IEnumerable<TheoryDataRow<string>> WithSeveralTools() =>
		Under(CaseRule.ToolOrder).Where(row => CaseSettings.Read(Path.Combine(Folder, row.Data)).Tools.Count > 1);

	private static IEnumerable<TheoryDataRow<string>> Named(Func<string, bool> chosen) =>
		Directory.EnumerateFiles(Folder, CaseSettings.FileName, SearchOption.AllDirectories)
			.Select(file => Path.GetRelativePath(Folder, Path.GetDirectoryName(file)!).Replace('\\', '/'))
			.Order(StringComparer.Ordinal)
			.Where(chosen)
			.Select(name => new TheoryDataRow<string>(name) { Traits = { [AreaTrait] = [name.Split('/')[0]] } });
}
