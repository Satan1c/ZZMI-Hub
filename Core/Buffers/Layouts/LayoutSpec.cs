using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Buffers.Layouts;

public static partial class LayoutSpec
{
	[GeneratedRegex(@"^(?<semantic>[A-Z_]+?)(?<index>\d+):(?<format>\w+)$", RegexOptions.IgnoreCase)]
	private static partial Regex ElementRegex();

	public static VertexLayout Parse(string spec) =>
		Parse(spec.Split([',', ';', '\n', '\r', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries));

	public static VertexLayout Parse(IEnumerable<string> elements) =>
		VertexLayout.Sequential(elements.Select(Element));

	public static IReadOnlyList<string> Elements(VertexLayout layout) =>
		layout.Elements.Select(e => $"{e.Name}:{e.Format.Name}").ToList();

	public static string Describe(this VertexLayout layout) => string.Join(", ", Elements(layout));

	private static (string Semantic, int Index, ElementFormat Format) Element(string text)
	{
		var match = ElementRegex().Match(text.Trim());
		if (!match.Success)
			throw new MessageException(MessageCode.BadLayoutElement, text);

		return (match.Groups["semantic"].Value.ToUpperInvariant(), int.Parse(match.Groups["index"].Value), ElementFormat.Parse(match.Groups["format"].Value));
	}
}
