using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Buffers.Formats;

public enum ComponentType
{
	Float,
	UNorm,
	SNorm,
	UInt,
	SInt,
}

public sealed partial record ElementFormat(string Name, int Components, int BitsPerComponent, ComponentType Type)
{
	public int ByteSize => Components * BitsPerComponent / 8;

	public int ComponentBytes => BitsPerComponent / 8;

	[GeneratedRegex(@"^(?:DXGI_FORMAT_)?(?<channels>(?:[RGBA][0-9]{1,2})+)_(?<type>FLOAT|UNORM|SNORM|UINT|SINT)$", RegexOptions.IgnoreCase)]
	private static partial Regex FormatRegex();

	[GeneratedRegex(@"[RGBA]([0-9]+)", RegexOptions.IgnoreCase)]
	private static partial Regex ChannelRegex();

	public static readonly IReadOnlyList<string> All =
	[
		.. from channels in new[] { "RGBA", "RGB", "RG", "R" }
		   from bits in new[] { 32, 16, 8 }
		   from type in Enum.GetValues<ComponentType>()
		   where !(type == ComponentType.Float && bits == 8)
		   select string.Concat(channels.Select(c => $"{c}{bits}")) + "_" + type.ToString().ToUpperInvariant(),
	];

	public static ElementFormat Parse(string text) =>
		TryParse(text, out var format) ? format : throw new MessageException(MessageCode.UnsupportedFormat, text);

	public static bool TryParse(string text, out ElementFormat format)
	{
		format = null!;
		var match = FormatRegex().Match(text.Trim());
		if (!match.Success)
			return false;

		var widths = ChannelRegex().Matches(match.Groups["channels"].Value).Select(m => int.Parse(m.Groups[1].Value)).ToArray();
		if (widths.Distinct().Count() != 1 || widths[0] is not (8 or 16 or 32))
			return false;

		var type = Enum.Parse<ComponentType>(match.Groups["type"].Value, ignoreCase: true);
		if (type == ComponentType.Float && widths[0] == 8)
			return false;

		var name = match.Groups["channels"].Value.ToUpperInvariant() + "_" + match.Groups["type"].Value.ToUpperInvariant();
		format = new ElementFormat(name, widths.Length, widths[0], type);
		return true;
	}

	public string Label => $"{"RGBA"[..Components]} {BitsPerComponent} {Type.ToString().ToUpperInvariant()}";

	public override string ToString() => Name;
}
