using System.Runtime.InteropServices;
using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli;

public sealed partial class ManualConversionTests
{
	private const string Color = "COLOR0:R8G8B8A8_UNORM";

	private static readonly byte[] ColorBytes = [1, 2, 3, 4];
	private static readonly float[] Numbers = [0.25f, -2, 2.5f, 300_000];

	private static readonly Dictionary<string, string[]> Written = new()
	{
		["32_FLOAT"] = ["0000803E", "000000C0", "00002040", "007C9248"],
		["32_UINT"] = ["00000000", "00000000", "02000000", "E0930400"],
		["32_SINT"] = ["00000000", "FEFFFFFF", "02000000", "E0930400"],
		["16_FLOAT"] = ["0034", "00C0", "0041", "007C"],
		["16_UNORM"] = ["0040", "0000", "FFFF", "FFFF"],
		["16_SNORM"] = ["0020", "0180", "FF7F", "FF7F"],
		["16_UINT"] = ["0000", "0000", "0200", "FFFF"],
		["16_SINT"] = ["0000", "FEFF", "0200", "FF7F"],
		["8_UNORM"] = ["40", "00", "FF", "FF"],
		["8_SNORM"] = ["20", "81", "7F", "7F"],
		["8_UINT"] = ["00", "00", "02", "FF"],
		["8_SINT"] = ["00", "FE", "02", "7F"],
	};

	private static readonly Dictionary<string, (string Bytes, float Number)[]> Read = new()
	{
		["32_FLOAT"] = [("0000803E", 0.25f), ("000000C0", -2), ("0000C0FF", float.NaN), ("0000807F", float.PositiveInfinity)],
		["32_UINT"] = [("00000000", 0), ("01000000", 1), ("E0930400", 300_000), ("FFFFFFFF", 4_294_967_296)],
		["32_SINT"] = [("00000000", 0), ("FFFFFFFF", -1), ("E0930400", 300_000), ("00000080", -2_147_483_648)],
		["16_FLOAT"] = [("0034", 0.25f), ("00C0", -2), ("00FE", float.NaN), ("007C", float.PositiveInfinity)],
		["16_UNORM"] = [("0000", 0), ("FFFF", 1), ("3333", 0.2f), ("0080", (float)(32768 / 65535.0))],
		["16_SNORM"] = [("0000", 0), ("FF7F", 1), ("0180", -1), ("0080", -1)],
		["16_UINT"] = [("0000", 0), ("0100", 1), ("0080", 32768), ("FFFF", 65535)],
		["16_SINT"] = [("0000", 0), ("FFFF", -1), ("0080", -32768), ("FF7F", 32767)],
		["8_UNORM"] = [("00", 0), ("FF", 1), ("33", 0.2f), ("80", (float)(128 / 255.0))],
		["8_SNORM"] = [("00", 0), ("7F", 1), ("81", -1), ("80", -1)],
		["8_UINT"] = [("00", 0), ("01", 1), ("80", 128), ("FF", 255)],
		["8_SINT"] = [("00", 0), ("FF", -1), ("80", -128), ("7F", 127)],
	};

	public static TheoryData<string> Supported => [.. ElementFormat.All.Except(Refused)];

	public static TheoryData<string> Unsupported => [.. Refused];

	private static IEnumerable<string> Refused => ElementFormat.All.Where(format => format.Contains("32_") && format.EndsWith("NORM"));

	[Theory]
	[MemberData(nameof(Supported))]
	public void Numbers_are_written_in_every_format(string name)
	{
		var format = ElementFormat.Parse(name);
		var numbers = MemoryMarshal.AsBytes(Numbers.AsSpan(0, format.Components));
		using var mods = Mod(4 + numbers.Length, Twice([.. ColorBytes, .. numbers]));

		var run = Convert(mods, $"{Color}, TEXCOORD0:{Floats(format)}", $"TEXCOORD0:{name}, {Color}");

		Assert.Equal(0, run.ExitCode);
		Assert.Equal(Twice([.. Bytes(Written[Component(format)].Take(format.Components)), .. ColorBytes]), Buffer(mods));
	}

	[Theory]
	[MemberData(nameof(Supported))]
	public void Every_format_is_read_as_numbers(string name)
	{
		var format = ElementFormat.Parse(name);
		var components = Read[Component(format)].Take(format.Components).ToArray();
		var numbers = components.Select(component => component.Number).ToArray();
		using var mods = Mod(4 + format.ByteSize, Twice([.. ColorBytes, .. Bytes(components.Select(component => component.Bytes))]));

		var run = Convert(mods, $"{Color}, TEXCOORD0:{name}", $"TEXCOORD0:{Floats(format)}, {Color}");

		Assert.Equal(0, run.ExitCode);
		Assert.Equal(Twice([.. MemoryMarshal.AsBytes(numbers.AsSpan()), .. ColorBytes]), Buffer(mods));
	}

	[Theory]
	[MemberData(nameof(Unsupported))]
	public void A_format_with_32_bit_normalised_numbers_is_refused(string name)
	{
		var format = ElementFormat.Parse(name);
		byte[] vertex = [.. ColorBytes, .. new byte[format.ByteSize]];
		using var mods = Mod(vertex.Length, vertex);

		var run = Convert(mods, $"{Color}, TEXCOORD0:{name}", $"TEXCOORD0:{Floats(format)}, {Color}");

		Assert.Contains(name, run.Output);
		Assert.Equal(vertex, Buffer(mods));
	}

	[Theory]
	[InlineData(1)]
	[InlineData(7)]
	[InlineData(9)]
	[InlineData(17)]
	public void A_buffer_that_ends_inside_a_vertex_is_refused(int length)
	{
		var data = Enumerable.Range(0, length).Select(i => (byte)i).ToArray();
		using var mods = Mod(8, data);

		var run = Convert(mods, $"{Color}, TEXCOORD0:R16G16_FLOAT", $"TEXCOORD0:R32G32_FLOAT, {Color}");

		Assert.Contains("ResourceBuffer", run.Output);
		Assert.Equal(data, Buffer(mods));
	}

	[Fact]
	public void An_empty_buffer_stays_empty()
	{
		using var mods = Mod(8, []);

		var run = Convert(mods, $"{Color}, TEXCOORD0:R16G16_FLOAT", $"TEXCOORD0:R32G32_FLOAT, {Color}");

		Assert.Equal(0, run.ExitCode);
		Assert.Empty(Buffer(mods));
	}

	private static RunOutcome Convert(OutdatedMods mods, string from, string to) =>
		HubProgram.Run("layout", mods.Folder, "--resource", "ResourceBuffer", "--from", from, "--to", to);

	private static string Component(ElementFormat format) => $"{format.BitsPerComponent}_{format.Name.Split('_')[1]}";

	private static string Floats(ElementFormat format) => string.Concat("RGBA"[..format.Components].Select(channel => $"{channel}32")) + "_FLOAT";

	private static byte[] Bytes(IEnumerable<string> components) => System.Convert.FromHexString(string.Concat(components));

	private static byte[] Twice(byte[] vertex) => [.. vertex, .. vertex];
}
