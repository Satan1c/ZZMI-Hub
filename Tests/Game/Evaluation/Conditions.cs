using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Expressions;

namespace ZZMI_Hub.Tests.Game.Evaluation;

internal sealed partial class Conditions(IReadOnlyDictionary<string, double> variables)
{
	private readonly Stack<(bool Live, bool Taken)> _open = new();

	[GeneratedRegex(@"(?<!\$)\b(DRAW_TYPE|first_index|index_count)\b", RegexOptions.IgnoreCase)]
	private static partial Regex GameNameRegex();

	public bool AreMet => _open.All(o => o.Live);

	public bool Take(string line)
	{
		var words = line.Replace("else if ", "elif ", StringComparison.OrdinalIgnoreCase).Split(' ', 2);
		var word = words[0].ToLowerInvariant();
		if (word is not ("if" or "elif" or "else" or "endif"))
			return false;

		var taken = word != "if" && _open.Pop().Taken;
		if (word == "endif")
			return true;

		var holds = !taken && AreMet && (word == "else" || Value(words[1], variables) != 0);
		_open.Push((holds, taken || holds));

		return true;
	}

	public static double Value(string expression, IReadOnlyDictionary<string, double> variables) =>
		ExprParser.Parse(GameNameRegex().Replace(expression, "$$$1"))?.Evaluate(variables)
			?? throw new InvalidOperationException($"'{expression}' has no value outside the game, so the case has to opt out of {Cases.CaseRule.SameDraws}.");
}
