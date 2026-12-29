using System.Globalization;

namespace ZZMI_Hub.Tests.Game.Evaluation;

internal static class FadedDraw
{
	public const string Alpha = "alpha";
	private const string TtlList = @"CommandList\TTL\Draw";
	private static readonly string[] Channels = ["blend_factor[0]", "blend_factor[1]", "blend_factor[2]"];
	private static readonly string[] Arguments = ["_1", "_2", "_3"];

	public static bool IsTtl(string list) => list.Equals(TtlList, StringComparison.OrdinalIgnoreCase);

	public static string? AlphaOf(ModSection shader)
	{
		var factors = Channels.Select(channel => Factor(shader.Setting(channel))).ToList();

		return factors.Contains(null) ? null : Text(factors.Average()!.Value);
	}

	private static double? Factor(string? setting) =>
		double.TryParse(setting, NumberStyles.Float, CultureInfo.InvariantCulture, out var factor) ? factor : null;

	public static (string Alpha, string Arguments) TakeTtl(Dictionary<string, double> variables)
	{
		var arguments = string.Join(',', Arguments.Select(a => variables.GetValueOrDefault(a)));
		foreach (var argument in Arguments)
			variables.Remove(argument);

		return (Text(variables[Alpha]), arguments);
	}

	private static string Text(double alpha) => Math.Round(Math.Clamp(alpha, 0, 1), 3).ToString(CultureInfo.InvariantCulture);
}
