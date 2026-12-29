using System.Text;
using ZZMI_Hub.Core.Ini;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class IniBytesTests
{
	private static readonly Dictionary<string, byte[]> Inis = new()
	{
		["that is empty"] = [],
		["with only a byte order mark"] = [.. Encoding.UTF8.Preamble],
		["with two byte order marks"] = [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.Preamble, .. "[Constants]"u8],
		["in UTF-8"] = [.. "; é € 💀\r\n[Constants]\r\n"u8],
		["with an ANSI letter at the start"] = [0xE9, .. " = 1\n[Constants]\n"u8],
		["with an ANSI letter in the middle"] = [.. "; caf"u8, 0xE9, .. " é\n[Constants]\n"u8],
		["with an ANSI letter at the end"] = [.. "[Constants]\n; caf"u8, 0xE9],
		["with an ANSI letter behind a byte order mark"] = [.. Encoding.UTF8.Preamble, 0xE9, .. " = 1\n[Constants]\n"u8],
		["with nothing but bytes that are not text"] = [0x80, 0xBF, 0xC0, 0xF5, 0xFF],
		["with a sequence cut off at the end"] = [.. "[Constants]\n; "u8, 0xF0, 0x9F, 0x92],
		["with a sequence cut off by another one"] = [.. "; "u8, 0xE2, 0x82, .. "é"u8, 0xF0, 0x9F, .. "\n[Constants]\n"u8],
		["with surrogates written as UTF-8"] = [.. "; "u8, 0xED, 0xB2, 0x80, 0xED, 0xA0, 0xBD, 0xED, 0xB3, 0xBF, .. "\n[Constants]\n"u8],

		// The second half of the skull in UTF-16 is U+DC80, which also stands for the byte 0x80.
		["with a skull beside the byte of its second half"] = [.. "; "u8, 0x80, .. "💀"u8, 0x80, .. "\n[Constants]\n"u8],
	};

	public static TheoryData<string> Names => [.. Inis.Keys];

	[Theory]
	[MemberData(nameof(Names))]
	public void An_unedited_ini_is_written_with_the_same_bytes(string name)
	{
		var ini = IniDocument.FromBytes(Inis[name], "mod.ini");

		Assert.Equal(Inis[name], ini.ToBytes());
	}
}
