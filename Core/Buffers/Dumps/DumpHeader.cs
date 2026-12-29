using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Core.Buffers.Layouts;

namespace ZZMI_Hub.Core.Buffers.Dumps;

public sealed class DumpHeader
{
	public const string VertexDataMarker = "vertex-data:";

	public required IReadOnlyDictionary<string, string> Fields { get; init; }

	public required VertexLayout Layout { get; init; }

	public IReadOnlyList<DrawRange> Draws { get; init; } = [];

	public int? Int(string field) => Fields.TryGetValue(field, out var text) && int.TryParse(text, out var value) ? value : null;

	public static DumpHeader Parse(string text)
	{
		var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		var elements = new List<Dictionary<string, string>>();
		var draws = new DrawRanges();

		foreach (var raw in DumpLines.Of(text))
		{
			var line = raw.TrimEnd();
			if (line == VertexDataMarker || DumpLines.IsIndexTriangle(line))
				break;

			if (line.StartsWith("element[", StringComparison.Ordinal))
			{
				elements.Add(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
				continue;
			}

			var colon = line.IndexOf(':');
			if (colon <= 0)
				continue;

			var key = line[..colon].Trim();
			var value = line[(colon + 1)..].Trim();
			if (line.StartsWith("  ", StringComparison.Ordinal) && elements.Count > 0)
			{
				elements[^1][key] = value;
				continue;
			}

			fields[key] = value;
			draws.Read(key, value);
		}

		return new DumpHeader { Fields = fields, Layout = BuildLayout(fields, elements), Draws = draws.All };
	}

	private static VertexLayout BuildLayout(Dictionary<string, string> fields, List<Dictionary<string, string>> elements)
	{
		var placed = new List<VertexElement>();
		foreach (var element in elements)
		{
			if (!element.TryGetValue("SemanticName", out var semantic) ||
			    !element.TryGetValue("Format", out var formatText) ||
			    !ElementFormat.TryParse(formatText, out var format))
				continue;

			var index = int.TryParse(element.GetValueOrDefault("SemanticIndex"), out var i) ? i : 0;
			var offset = int.TryParse(element.GetValueOrDefault("AlignedByteOffset"), out var o) ? o : placed.LastOrDefault()?.End ?? 0;
			placed.Add(new VertexElement(semantic, index, format, offset));
		}

		var stride = int.TryParse(fields.GetValueOrDefault("stride"), out var s) ? s : (int?)null;
		return placed.Count == 0 ? VertexLayout.Empty : new VertexLayout(placed, stride);
	}
}
