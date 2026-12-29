using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Queries;

public enum VariableRole
{
	Global,
	Local,
	Use,
	Assignment,
}

public sealed record VariableOccurrence(
	VariableRole Role, string Name, IniSection Section, int Line, IReadOnlyList<IniBranch> Scope, bool Locked = false, bool Persistent = false)
{
	public bool IsUse => Role is VariableRole.Use or VariableRole.Assignment;

	public bool IsNamespaced => Name.StartsWith(@"$\", StringComparison.Ordinal);

	public bool Encloses(IReadOnlyList<IniBranch> scope) => Scope.Count <= scope.Count && Scope.Zip(scope).All(pair => pair.First == pair.Second);
}

public static partial class IniVariables
{
	[GeneratedRegex(@"\$(?:\\(?:[^\\\s=<>!&|+*/(),\[\]-]+\\)+)?[A-Za-z_]\w*(?![\w\[\\])")]
	private static partial Regex VariableRegex();

	public static IEnumerable<string> Names(string text) => VariableRegex().Matches(text).Select(m => m.Value);

	public static IEnumerable<Range> Ranges(string text) => VariableRegex().Matches(text).Select(m => new Range(m.Index, m.Index + m.Length));

	public static IEnumerable<VariableOccurrence> Variables(this IniDocument ini) =>
		ini.Sections.Where(HasVariables).SelectMany(section => In(section, section.Body, []));

	private static readonly HashSet<string> NotExpressions = new(["filename", "data"], StringComparer.OrdinalIgnoreCase);

	private static bool HasVariables(IniSection section) =>
		section.Kind is not (IniSectionKind.Include or IniSectionKind.Settings or IniSectionKind.Other);

	private static IEnumerable<VariableOccurrence> In(IniSection section, List<IniNode> nodes, IReadOnlyList<IniBranch> scope)
	{
		foreach (var node in nodes)
		{
			var found = node switch
			{
				IniEntry entry => Entry(section, entry, scope),
				IniConditional block => Block(section, block, scope),
				_ => [],
			};
			foreach (var occurrence in found)
				yield return occurrence;
		}
	}

	private static IEnumerable<VariableOccurrence> Entry(IniSection section, IniEntry entry, IReadOnlyList<IniBranch> scope)
	{
		var role = entry.Has("global") ? VariableRole.Global : entry.Has("local") ? VariableRole.Local : VariableRole.Assignment;

		var value = NotExpressions.Contains(entry.Key) ? "" : entry.ValueCode;
		foreach (var use in section.Uses(value, entry.Line, scope))
			yield return use;

		if (VariableRegex().Match(entry.Key) is { Success: true } key && key.Value.Length == entry.Key.Length)
			yield return new VariableOccurrence(role, key.Value, section, entry.Line, scope, entry.Has("locked"), entry.Has("persist"));
		else
			foreach (var use in section.Uses(entry.Key, entry.Line, scope))
				yield return use;
	}

	private static bool Has(this IniEntry entry, string modifier) => entry.Modifiers.Contains(modifier, StringComparer.OrdinalIgnoreCase);

	private static IEnumerable<VariableOccurrence> Block(IniSection section, IniConditional block, IReadOnlyList<IniBranch> scope) =>
		block.Branches.SelectMany(branch =>
			section.Uses(branch.Condition ?? "", branch.Line, scope).Concat(In(section, branch.Body, [.. scope, branch])));

	private static IEnumerable<VariableOccurrence> Uses(this IniSection section, string text, int line, IReadOnlyList<IniBranch> scope) =>
		VariableRegex().Matches(text).Select(m => new VariableOccurrence(VariableRole.Use, m.Value, section, line, scope));
}
