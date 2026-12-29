namespace ZZMI_Hub.Core.Ini.Expressions;

public static class ExprWalk
{
	public static IEnumerable<ExprNode> Nodes(this ExprNode node)
	{
		var pending = new Stack<ExprNode>();
		pending.Push(node);

		while (pending.TryPop(out var current))
		{
			yield return current;

			foreach (var child in Children(current).Reverse())
				pending.Push(child);
		}
	}

	public static int Depth(this ExprNode node)
	{
		var deepest = 0;
		var pending = new Stack<(ExprNode Node, int Depth)>();
		pending.Push((node, 1));

		while (pending.TryPop(out var item))
		{
			deepest = Math.Max(deepest, item.Depth);

			foreach (var child in Children(item.Node))
				pending.Push((child, item.Depth + 1));
		}

		return deepest;
	}

	private static ExprNode[] Children(ExprNode node) => node switch
	{
		ParenExpr paren => [paren.Inner],
		UnaryExpr unary => [unary.Operand],
		BinaryExpr binary => [binary.Left, binary.Right],
		FunctionExpr function => [function.Argument],
		_ => [],
	};
}
