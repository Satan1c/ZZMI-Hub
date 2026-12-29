using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.IniRewriter.Menus;

internal static partial class ToggleStates
{
	[GeneratedRegex(@"^\s*-?\d+(?:\.\d+)?(?:,-?\d+(?:\.\d+)?)+\s*$")]
	private static partial Regex StatesCommentRegex();

	public static string? Of(IniDocument ini, string variable) =>
		VariableStates.Of(ini, variable) is { Count: > 0 } states ? string.Join(',', states) : null;

	public static IniComment? NoteAbove(ScopedEntry line)
	{
		var at = line.Container.IndexOf(line.Entry);

		return at > 0 && line.Container[at - 1] is IniComment comment && StatesCommentRegex().IsMatch(comment.Text) ? comment : null;
	}
}
