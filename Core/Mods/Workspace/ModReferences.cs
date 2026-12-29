using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

internal sealed class ModReferences
{
	private const string BuiltInPrefix = "BuiltIn";

	private ModReferences(IReadOnlySet<string> namespaces, IReadOnlySet<string> files)
	{
		Namespaces = namespaces;
		Files = files;
	}

	public IReadOnlySet<string> Namespaces { get; }

	public IReadOnlySet<string> Files { get; }

	public static ModReferences Of(ModContext mod)
	{
		var namespaces = new HashSet<string>(SectionNamespaces(mod.Ini).Concat(VariableNamespaces(mod.Ini)), StringComparer.OrdinalIgnoreCase);
		var files = new HashSet<string>(mod.Analysis.Resources.Values.Select(PathOf).OfType<string>(), ModFiles.PathComparer);

		return new ModReferences(namespaces, files);
	}

	private static string? PathOf(ResourceInfo resource)
	{
		try
		{
			return resource.FullPath;
		}
		catch (Exception exception) when (NamedFiles.IsUnreadable(exception))
		{
			return null;
		}
	}

	private static IEnumerable<string> SectionNamespaces(IniDocument ini) =>
		UsedNames.In(ini)
			.Where(name => !name.StartsWith(BuiltInPrefix, StringComparison.OrdinalIgnoreCase))
			.Select(SectionResolver.Unqualify)
			.OfType<(string Space, string Name)>()
			.Select(parts => parts.Space);

	private static IEnumerable<string> VariableNamespaces(IniDocument ini) =>
		ini.Variables().Where(variable => variable.IsNamespaced).Select(variable => variable.Name[2..variable.Name.LastIndexOf('\\')]);
}
