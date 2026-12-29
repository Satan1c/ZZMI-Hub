using System.Collections.Frozen;
using System.Globalization;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Tools.Ttl;

internal static class TtlShaders
{
	private const string Blend = "ADD BLEND_FACTOR INV_BLEND_FACTOR";
	private static readonly FrozenSet<string> Allowed = FrozenSet.Create(StringComparer.OrdinalIgnoreCase,
		[
			"blend", "alpha", "blend_factor[0]", "blend_factor[1]", "blend_factor[2]", "blend_factor[3]",
			"depth_stencil_state_merge", "depth_write_mask", "stencil_enable", "handling", "cull", "drawindexed",
		]);

	public static bool IsCandidate(IniSection section) =>
		section.Value("blend") is { } blend &&
		string.Join(' ', blend.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Equals(Blend, StringComparison.OrdinalIgnoreCase);

	public static TtlShader? Read(IniSection section, out Message? problem)
	{
		problem = null;

		if (Unsupported(section) is { } key)
			problem = Message.Of(MessageCode.TtlUnsupportedKey, key);
		else if (Draw(section) is not { } draw)
			problem = Message.Of(MessageCode.TtlNoSingleDraw);
		else if (TtlAlpha.Of(section) is not { } alpha)
			problem = Message.Of(MessageCode.TtlNoAlpha);
		else
			return new TtlShader(alpha, draw[0], draw[1], draw[2]);

		return null;
	}

	private static string? Unsupported(IniSection section) =>
		section.Body.OfType<IniConditional>().Any() ? "if" : section.Walk().Select(e => e.Entry.Key).FirstOrDefault(key => !Allowed.Contains(key));

	private static int[]? Draw(IniSection section)
	{
		var draws = section.Walk().Where("drawindexed").ToList();
		if (draws.Count != 1)
			return null;

		var numbers = ParseInts(draws[0].Entry.ValueCode);

		return numbers.Length == 3 && numbers.All(n => n.HasValue) ? [.. numbers.Select(n => n!.Value)] : null;
	}

	private static int?[] ParseInts(string value) =>
		[.. value.Split(',').Select(p => int.TryParse(p.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : (int?)null)];
}
