using System.Text;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Expressions;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;

namespace ZZMI_Hub.Core.Mods.Workspace;

internal static class UnusableValues
{
	public static Message? In(SharedIni ini) =>
		ini.IsPlainAscii ? null : PathWithNull(ini.Document) ?? ConditionWithOtherDigits(ini.Document);

	private static Message? PathWithNull(IniDocument ini) =>
		ini.Walk().FirstOrDefault(line => IsPath(line) && line.Entry.ValueCode.Contains('\0')) is { Entry: var entry }
			? Message.Of(MessageCode.PathWithNull, entry.Key, entry.Line)
			: null;

	private static bool IsPath(ScopedEntry line) => line.Section.Kind switch
	{
		IniSectionKind.Include => true,
		IniSectionKind.Resource => line.Entry.Is("filename"),
		IniSectionKind.CustomShader => KnownKeys.ShaderStages.Contains(line.Entry.Key, StringComparer.OrdinalIgnoreCase),
		_ => false,
	};

	private static Message? ConditionWithOtherDigits(IniDocument ini) =>
		ini.Sections.SelectMany(section => section.Branches()).Select(OtherDigits).FirstOrDefault(problem => problem is not null);

	private static Message? OtherDigits(IniBranch branch)
	{
		var tokens = ExprLexer.Tokenize(branch.Condition ?? "") ?? [];
		var number = tokens.FirstOrDefault(token => token.Kind == ExprTokenKind.Number && !Ascii.IsValid(token.Text)).Text;

		return number is null ? null : Message.Of(MessageCode.NumberWithOtherDigits, number, branch.Line);
	}
}
