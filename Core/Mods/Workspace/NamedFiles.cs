using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Files;

namespace ZZMI_Hub.Core.Mods.Workspace;

internal static class NamedFiles
{
	public static List<string> InResources(string iniPath, ModFiles files) => InResources(files.Inis.Open(iniPath).Document, FolderOf(iniPath), files);

	public static List<string> InResourcesAndIncludes(string iniPath, ModFiles files)
	{
		var (ini, folder) = (files.Inis.Open(iniPath).Document, FolderOf(iniPath));
		var resources = ini.OfKind(IniSectionKind.Resource).Select(section => section.Value("filename")).OfType<string>();
		var included = ini.OfKind(IniSectionKind.Include)
			.SelectMany(section => section.Body.OfType<IniEntry>())
			.Where(entry => entry.Is("include"))
			.Select(entry => entry.Value)
			.OfType<string>();

		return [.. resources.Concat(included).Select(name => Locate(name, folder, files))];
	}

	public static bool IsUnreadable(Exception exception) =>
		exception is IOException or UnauthorizedAccessException or MessageException or ArgumentException;

	private static List<string> InResources(IniDocument ini, string folder, ModFiles files) =>
		[.. ini.OfKind(IniSectionKind.Resource).Select(section => new ResourceInfo(section, folder, files).FullPath).OfType<string>()];

	private static string Locate(string name, string folder, ModFiles files)
	{
		try
		{
			return files.Resolve(name, folder);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			// Ignored: this hides only the spelling on disk, and a comparison of paths ignores the case.
			return ModFiles.AsSpelled(name, folder);
		}
	}

	private static string FolderOf(string iniPath) => Path.GetDirectoryName(iniPath)!;
}
