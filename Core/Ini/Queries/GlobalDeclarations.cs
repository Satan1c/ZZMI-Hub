namespace ZZMI_Hub.Core.Ini.Queries;

public static class GlobalDeclarations
{
	public static IEnumerable<(IniDocument Owner, VariableOccurrence Global)> In(
		IEnumerable<IniDocument> documents, string space, Func<IniDocument, IEnumerable<VariableOccurrence>>? variables = null)
	{
		variables ??= ini => ini.Variables();

		return documents
			.Where(ini => space.Equals(ini.Namespace, StringComparison.OrdinalIgnoreCase))
			.SelectMany(ini => variables(ini).Where(o => o.Role == VariableRole.Global).Select(o => (ini, o)));
	}

	public static (IniDocument Owner, VariableOccurrence Global)? Find(
		IEnumerable<IniDocument> documents, string space, string name, Func<IniDocument, IEnumerable<VariableOccurrence>>? variables = null)
	{
		foreach (var declaration in In(documents, space, variables))
		{
			if (declaration.Global.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
				return declaration;
		}

		return null;
	}
}
