namespace ZZMI_Hub.Core.Ini.Expressions;

public static class ExprEvaluator
{
	public static bool? IsTrue(this ExprNode node, IReadOnlyDictionary<string, double> variables) =>
		node.Evaluate(variables) is { } value ? value != 0 : null;
}
