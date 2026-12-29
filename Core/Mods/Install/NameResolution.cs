namespace ZZMI_Hub.Core.Mods.Install;

public enum NameResolution
{
	Defined,
	Undefined,
	NamespaceMissing,
	NotInNamespace,
	Unknown,
}

public readonly record struct ResolvedName(NameResolution Kind, string? Namespace = null);
