namespace ZZMI_Hub.Gui.ViewModels.Wording;

public static class ResourceNames
{
	const string Prefix = "Resource";

	public static string Display(string name)
	{
		var rest = StartsWithPrefix(name) ? WithoutSeparator(name[Prefix.Length..]) : name;

		return rest.Length > 0 ? rest : name;
	}

	static string WithoutSeparator(string rest) =>
		rest.StartsWith('.') || rest.StartsWith('_') ? rest[1..] : rest;

	static bool StartsWithPrefix(string name) =>
		name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)
		&& name.Length > Prefix.Length
		&& IsBoundary(name[Prefix.Length]);

	static bool IsBoundary(char next) =>
		char.IsUpper(next) || char.IsDigit(next) || next is '_' or '.';
}
