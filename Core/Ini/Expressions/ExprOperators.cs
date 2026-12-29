using System.Collections.Frozen;
using System.Numerics;

namespace ZZMI_Hub.Core.Ini.Expressions;

public static class ExprOperators
{
	public static readonly FrozenDictionary<string, Func<double, double>> Unary = new Dictionary<string, Func<double, double>>
	{
		["!"] = x => Bool(x == 0),
		["~"] = x => ~(int)x,
		["-"] = x => -x,
		["+"] = x => x,
	}.ToFrozenDictionary(EqualityComparer<string>.Default);

	public static readonly FrozenDictionary<string, Func<double, double, double>> Binary = new Dictionary<string, Func<double, double, double>>
	{
		["||"] = (a, b) => Bool(a != 0 || b != 0),
		["&&"] = (a, b) => Bool(a != 0 && b != 0),
		["|"] = (a, b) => (int)a | (int)b,
		["^"] = (a, b) => (int)a ^ (int)b,
		["&"] = (a, b) => (int)a & (int)b,
		["=="] = (a, b) => Bool(a == b),
		["!="] = (a, b) => Bool(a != b),
		["==="] = (a, b) => Bool(a == b),
		["!=="] = (a, b) => Bool(a != b),
		["<"] = (a, b) => Bool(a < b),
		["<="] = (a, b) => Bool(a <= b),
		[">"] = (a, b) => Bool(a > b),
		[">="] = (a, b) => Bool(a >= b),
		["<<"] = (a, b) => (int)a << (int)b,
		[">>"] = (a, b) => (int)a >> (int)b,
		["+"] = (a, b) => a + b,
		["-"] = (a, b) => a - b,
		["*"] = (a, b) => a * b,
		["/"] = (a, b) => a / b,
		["//"] = (a, b) => Math.Floor(a / b),
		["%"] = (a, b) => a % b,
		["**"] = Math.Pow,
	}.ToFrozenDictionary(EqualityComparer<string>.Default);

	public static readonly FrozenDictionary<string, Func<double, double>?> Functions = new Dictionary<string, Func<double, double>?>(StringComparer.OrdinalIgnoreCase)
	{
		["countbits"] = x => BitOperations.PopCount((uint)(int)x),
		["sin"] = Math.Sin,
		["cos"] = Math.Cos,
		["tan"] = Math.Tan,
		["asin"] = Math.Asin,
		["acos"] = Math.Acos,
		["atan"] = Math.Atan,
		["abs"] = Math.Abs,
		["sign"] = x => Math.Sign(x),
		["ceil"] = Math.Ceiling,
		["floor"] = Math.Floor,
		["trunc"] = Math.Truncate,
		["round"] = x => Math.Round(x, MidpointRounding.AwayFromZero),
		["frac"] = x => x - Math.Floor(x),
		["sqrt"] = Math.Sqrt,
		["rsqrt"] = x => 1 / Math.Sqrt(x),
		["exp"] = Math.Exp,
		["exp2"] = x => Math.Pow(2, x),
		["log"] = Math.Log,
		["log2"] = Math.Log2,
		["saturate"] = x => Math.Clamp(x, 0, 1),
		["random"] = null,
	}.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

	public static readonly IReadOnlyDictionary<string, double> Constants = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
	{
		["inf"] = double.PositiveInfinity,
		["nan"] = double.NaN,
	};

	private static double Bool(bool value) => value ? 1 : 0;
}
