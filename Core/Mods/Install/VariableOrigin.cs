using ZZMI_Hub.Core.Ini;

namespace ZZMI_Hub.Core.Mods.Install;

public readonly record struct VariableOrigin(ResolvedName Resolved, bool Zzmi, InstalledVariable? Declaration = null)
{
	public bool Installed => Resolved.Kind == NameResolution.Defined;

	public bool Defined => Installed || Zzmi;

	public static VariableOrigin Of(LoaderInstall? install, string iniPath, IniDocument ini, string name)
	{
		var space = install?.NamespaceOf(iniPath, ini) ?? "";
		var resolved = install?.ResolveVariable(name, space) ?? new ResolvedName(NameResolution.Undefined);

		return new VariableOrigin(resolved, ZzmiGlobals.IsKnown(name, ini.Namespace ?? ""), install?.Declaration(name, space));
	}
}
