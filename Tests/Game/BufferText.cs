using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Game;

internal static partial class BufferText
{
	private const string Extension = ".txt";
	private const int TriangleSize = 3;
	private static readonly string[] Buffers = [".buf", ".ib"];

	[GeneratedRegex(@"(?<channels>(?:[RGBA]\d+)+)_(?<type>FLOAT|UNORM|SNORM|UINT|SINT)")]
	private static partial Regex FormatRegex();

	[GeneratedRegex(@"\d+")]
	private static partial Regex BitsRegex();

	public static bool IsBuffer(string path) => Buffers.Any(b => path.EndsWith(b, StringComparison.Ordinal));

	public static string DescriptionOf(string path) => path + Extension;

	public static FileSet Decode(FileSet files)
	{
		var buffers = files.Where(f => Describes(f.Key))
			.Select(f => KeyValuePair.Create(f.Key[..^Extension.Length], Parse(Encoding.UTF8.GetString(f.Value))));

		return files.Without(Describes).With(buffers);
	}

	public static string LayoutOf(byte[] description) => Encoding.UTF8.GetString(description).Split('\n')[0].Trim();

	public static byte[] Describe(byte[] buffer, string layout)
	{
		var elements = Elements(layout);
		var stride = elements.Sum(e => e.Sum(c => c.Size));
		var (vertices, separator) = elements is [[_]] ? (TriangleSize, " ") : (1, " | ");

		var lines = buffer.Chunk(stride * vertices)
			.Select(line => string.Join(separator, line.Chunk(stride).SelectMany(vertex => Values(vertex, elements))));

		return Encoding.UTF8.GetBytes(string.Join('\n', [layout, .. lines, ""]));
	}

	private static bool Describes(string path) => path.EndsWith(Extension, StringComparison.Ordinal) && IsBuffer(path[..^Extension.Length]);

	private static byte[] Parse(string text)
	{
		var lines = text.Split('\n', 2);
		var channels = Elements(lines[0]).SelectMany(e => e).ToList();
		var values = lines[1].Split([' ', '|', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

		return [.. values.SelectMany((value, i) => channels[i % channels.Count].Write(value))];
	}

	private static List<List<BufferChannel>> Elements(string layout) =>
	[
		.. FormatRegex().Matches(layout).Select(format => BitsRegex().Matches(format.Groups["channels"].Value)
			.Select(bits => Channel(int.Parse(bits.Value, CultureInfo.InvariantCulture), format.Groups["type"].Value)).ToList()),
	];

	private static BufferChannel Channel(int bits, string type) => new(bits / 8, type == "FLOAT", type[0] == 'S');

	private static List<string> Values(byte[] vertex, List<List<BufferChannel>> elements)
	{
		var offset = 0;

		return [.. elements.Select(element => string.Join(' ', element.Select(channel => channel.Read(vertex.AsSpan((offset += channel.Size) - channel.Size, channel.Size)))))];
	}
}
