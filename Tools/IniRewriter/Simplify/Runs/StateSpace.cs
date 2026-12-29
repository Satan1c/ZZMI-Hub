using System.Collections.Frozen;
using System.Globalization;
using ZZMI_Hub.Core.Ini.Expressions;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Runs;

internal sealed class StateSpace
{
	private const int MaxCells = 4096;
	private const int MaxValues = 64;

	private static readonly FrozenSet<string> Logic =
		new HashSet<string>(["==", "!=", "<", "<=", ">", ">=", "&&", "||"]).ToFrozenSet(EqualityComparer<string>.Default);

	private readonly int[] _strides;

	private StateSpace(List<string> texts, double[][] domains)
	{
		Texts = texts;
		Domains = domains;
		_strides = new int[domains.Length];

		var count = 1;
		for (var v = 0; v < domains.Length; v++)
		{
			_strides[v] = count;
			count *= domains[v].Length;
		}

		Count = count;
	}

	public IReadOnlyList<string> Texts { get; }

	public double[][] Domains { get; }

	public int Count { get; }

	public static StateSpace? Of(IEnumerable<ExprNode> trees, Func<string, IReadOnlyList<double>?> valuesOf)
	{
		var nodes = trees.Select(ExprPrinter.Unwrap).SelectMany(tree => tree.Nodes()).ToList();
		if (!nodes.All(Readable))
			return null;

		var texts = nodes.OfType<VariableExpr>().DistinctBy(v => v.Name, StringComparer.OrdinalIgnoreCase).Select(v => v.Text).ToList();
		var domains = texts.Select(text => valuesOf(new VariableExpr(text).Name)).ToList();
		if (texts.Count == 0 || domains.Any(d => d is null || d.Count > MaxValues || !d.All(Writable)))
			return null;

		if (domains.Aggregate(1L, (cells, d) => cells * d!.Count) > MaxCells || !Compared(nodes, texts, domains!))
			return null;

		return new StateSpace(texts, [.. domains.Select(d => d!.ToArray())]);
	}

	public int ValueIndex(int cell, int variable) => cell / _strides[variable] % Domains[variable].Length;

	public int Stride(int variable) => _strides[variable];

	public Dictionary<string, double> Values(int cell)
	{
		var values = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
		for (var v = 0; v < Domains.Length; v++)
			values[new VariableExpr(Texts[v]).Name] = Domains[v][ValueIndex(cell, v)];

		return values;
	}

	public static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

	private static bool Readable(ExprNode node) => node switch
	{
		NumberExpr => true,
		UnaryExpr unary => unary.Operator == "!",
		BinaryExpr binary => Logic.Contains(binary.Operator),
		VariableExpr variable => !variable.Text.Contains('\\'),
		_ => false,
	};

	private static bool Compared(List<ExprNode> nodes, List<string> texts, List<IReadOnlyList<double>?> domains)
	{
		foreach (var binary in nodes.OfType<BinaryExpr>())
		{
			var (variable, number) = (binary.Left, binary.Right) switch
			{
				(VariableExpr v, NumberExpr n) => (v, n),
				(NumberExpr n, VariableExpr v) => (v, n),
				_ => (null, null),
			};

			if (variable is not null && !domains[texts.FindIndex(t => new VariableExpr(t).Name.Equals(variable.Name, StringComparison.OrdinalIgnoreCase))]!.Contains(number!.Value))
				return false;
		}

		return true;
	}

	private static bool Writable(double value) => !Number(value).Contains('E');
}
