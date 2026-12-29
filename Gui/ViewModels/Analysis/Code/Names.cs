using ZZMI_Hub.Core.Ini;

namespace ZZMI_Hub.Gui.ViewModels.Analysis.Code;

public static class Names
{
	public static IEnumerable<CodeSpan> Of(string name, Role role)
	{
		var (prefix, rest) = IniSectionKinds.Split(name);
		if (prefix.Length > 0)
			yield return new CodeSpan(prefix, Role.Prefix);

		var space = rest.LastIndexOf('\\') + 1;
		if (space > 0)
			yield return new CodeSpan(rest[..space], Role.Comment);

		if (rest.Length > space)
			yield return new CodeSpan(rest[space..], role);
	}
}
