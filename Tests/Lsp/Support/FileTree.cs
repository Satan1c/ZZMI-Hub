namespace ZZMI_Hub.Tests.Lsp.Support;

internal static class FileTree
{
	public static SortedDictionary<string, string> Of(string folder) => new(
		Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
			.ToDictionary(file => Path.GetRelativePath(folder, file), File.ReadAllText),
		StringComparer.Ordinal);
}
