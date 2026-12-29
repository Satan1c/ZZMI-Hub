using System.Collections.Frozen;

namespace ZZMI_Hub.Core.Ini.Expressions;

public static class ExprClarity
{
	private static readonly FrozenSet<string> Bitwise =
		new HashSet<string>(["&", "|", "^", "<<", ">>"]).ToFrozenSet(EqualityComparer<string>.Default);

	public static bool Applies(string parentOperator, string childOperator) =>
		MixesBitwise(parentOperator, childOperator) || (parentOperator == "||" && childOperator == "&&");

	private static bool MixesBitwise(string parentOperator, string childOperator) =>
		parentOperator != childOperator && (Bitwise.Contains(parentOperator) || Bitwise.Contains(childOperator));
}
