using System.Globalization;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;

namespace ZZMI_Hub.Tools.Ttl;

internal static class TtlAlpha
{
	public static string? Of(IniSection shader)
	{
		var channels = Enumerable.Range(0, 3).Select(i => Parse(shader.Setting($"blend_factor[{i}]"))).ToList();
		if (channels.Any(c => c is null))
			return null;

		var alpha = channels.Distinct().Count() == 1 ? channels[0]!.Value : channels.Average(c => c!.Value);

		return Math.Round(Math.Clamp(alpha, 0, 1), 6).ToString("0.######", CultureInfo.InvariantCulture);
	}

	private static double? Parse(string? text) =>
		double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
}
