using System.Globalization;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Data.Glow.Checks;

internal static class BranchSlots
{
	private const string Prefix = @"Resource\ZZMI\";
	private const string UnlessNull = "unless_null";

	public static Dictionary<int, string> Of(List<IniNode> body, IReadOnlyDictionary<int, string> inherited)
	{
		var slots = new Dictionary<int, string>(inherited);

		foreach (var entry in body.OfType<IniEntry>())
		{
			if (Register(entry.Key) is { } register && Glow(entry.ValueCode) is { } name)
				slots[register] = name;
		}

		return slots;
	}

	private static int? Register(string key) =>
		key.StartsWith("ps-t", StringComparison.OrdinalIgnoreCase)
		&& int.TryParse(key.AsSpan(4), NumberStyles.None, CultureInfo.InvariantCulture, out var register)
			? register
			: null;

	private static string? Glow(string value)
	{
		var words = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
		var exact = words.Length is 2 or 3
			&& words[0].Equals("ref", StringComparison.OrdinalIgnoreCase)
			&& (words.Length == 2 || words[2].Equals(UnlessNull, StringComparison.OrdinalIgnoreCase))
			&& words[1].StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);
		if (!exact)
			return null;

		return GlowSlots.Names.FirstOrDefault(name => name.Equals(words[1][Prefix.Length..], StringComparison.OrdinalIgnoreCase));
	}
}
