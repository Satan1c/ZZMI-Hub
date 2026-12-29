using System.Collections.Frozen;
using System.Text.RegularExpressions;

namespace ZZMI_Hub.Core.Ini;

public static partial class KeyNames
{
	public const string CheckTextureOverride = "CheckTextureOverride";
	public const string Draw = "Draw";
	public const string DrawIndexed = "DrawIndexed";

	private static readonly IReadOnlyList<string> Commands =
	[
		CheckTextureOverride, Draw, DrawIndexed, "DrawIndexedInstanced", "DrawInstanced", "DrawAuto",
		"DrawIndexedInstancedIndirect", "DrawInstancedIndirect", "Dispatch", "DispatchIndirect",
	];

	private static readonly IReadOnlyList<string> Settings =
	[
		.. OverrideKeys.Names,
		"run", "this", "type", "stride", "filename", "data", "array", "condition", "key", "back", "persist",
		"match_dhash", "match_confidence",
	];

	private static readonly FrozenDictionary<string, string> Spellings =
		Commands.Concat(Settings).ToFrozenDictionary(name => name, StringComparer.OrdinalIgnoreCase);

	[GeneratedRegex("^(vb[0-9]+|ib|(vs|hs|ds|gs|ps|cs)-(t|cb|u|s)[0-9]+)$", RegexOptions.IgnoreCase)]
	private static partial Regex SlotRegex();

	public static string Canonical(string key)
	{
		if (Spellings.TryGetValue(key, out var spelling))
			return spelling;

		return SlotRegex().IsMatch(key) ? key.ToLowerInvariant() : key;
	}
}
