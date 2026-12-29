using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Ini.Queries;

namespace ZZMI_Hub.Core.Mods.Analysis;

public sealed partial record LayoutDeclaration(ScopedEntry Entry, string Slot, ElementOverride Change)
{
	[GeneratedRegex(@"^(?<slot>vb\d+)->Element(?<kind>Format|Offset)\(\s*(?<semantic>[A-Za-z_]+)\s*,\s*(?<index>\d+)\s*\)$", RegexOptions.IgnoreCase)]
	private static partial Regex KeyRegex();

	public static LayoutDeclaration? From(ScopedEntry entry)
	{
		var match = KeyRegex().Match(entry.Entry.Key);
		if (!match.Success)
			return null;

		var key = match.Groups["semantic"].Value.ToUpperInvariant() + match.Groups["index"].Value;
		var change = Parse(key, match.Groups["kind"].Value, entry.Entry.ValueCode.Trim());
		return change is null ? null : new LayoutDeclaration(entry, match.Groups["slot"].Value.ToLowerInvariant(), change);
	}

	public static string KeyFor(string slot, string kind, VertexElement element) =>
		$"{slot}->Element{kind}({element.Semantic}, {element.SemanticIndex})";

	private static ElementOverride? Parse(string key, string kind, string value)
	{
		if (kind.Equals("Format", StringComparison.OrdinalIgnoreCase))
			return ElementFormat.TryParse(value, out var format) ? new ElementOverride(key, Format: format) : null;

		return int.TryParse(value, out var offset) ? new ElementOverride(key, Offset: offset) : null;
	}
}
