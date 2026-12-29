using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class UnusableValueTests : IDisposable
{
	private readonly OutdatedMods _mods = new("free/mod.ini");

	public void Dispose() => _mods.Dispose();

	[Theory]
	[InlineData("[ResourceBody]\nfilename = bo\0dy.buf\n", "the path of `filename` on line 5 contains a null character")]
	[InlineData("[Include]\ninclude = bo\0dy.ini\n", "the path of `include` on line 5 contains a null character")]
	[InlineData("[CustomShaderDraw]\nPS = draw\0.hlsl\n", "the path of `PS` on line 5 contains a null character")]
	[InlineData("[Present]\nif $a == １\nendif\n", "`１` on line 5 is not a number")]
	[InlineData("[Present]\nif $a == 1\nelif $a == 2.５\nendif\n", "`2.５` on line 6 is not a number")]
	[InlineData("[Present]\nif $a == 1\nif 1e٣ > $a\nendif\nendif\n", "`1e٣` on line 6 is not a number")]
	public void The_mod_is_left_alone_and_the_message_names_the_line(string lines, string message)
	{
		_mods.Write("bad/mod.ini", OutdatedMods.Ini + lines);

		var run = _mods.Run("hash");

		Assert.Equal(2, run.ExitCode);
		Assert.Contains("bad/mod.ini could not be read: " + message, run.Output.Replace('\\', '/'));
		Assert.Equal(OutdatedMods.Ini + lines, _mods.Read("bad/mod.ini"));
		Assert.True(_mods.IsUpdated("free/mod.ini"));
	}

	[Theory]
	[InlineData("; the author's note: １\0\n")]
	[InlineData("[Present]\nif $value１ == 1\nendif\n")]
	[InlineData("[KeySwap]\nkey = \0\n")]
	public void Such_characters_elsewhere_do_no_harm(string lines)
	{
		_mods.Write("odd/mod.ini", OutdatedMods.Ini + lines);

		Assert.Equal(0, _mods.Run("hash").ExitCode);
		Assert.True(_mods.IsUpdated("odd/mod.ini"));
	}

	[Theory]
	[InlineData("$a = １")]
	[InlineData("$a = 0, １")]
	[InlineData("$a = １ - $a")]
	[InlineData("$a = ($a + 1) % ３")]
	[InlineData("$b = $a == １")]
	[InlineData("vb0->ElementFormat(TEXCOORD, 1) = R3２_UINT")]
	[InlineData("vb0->ElementFormat(TEXCOORD, 1) = R99999999999_UINT")]
	[InlineData("; Hair (１00)\ndrawindexed = 3, 0, 0")]
	[InlineData("; Hair (99999999999)\ndrawindexed = 3, 0, 0")]
	public void Other_digits_do_not_stop_the_analysis(string lines)
	{
		_mods.Write("odd/mod.ini", $"[Constants]\nglobal $a = 0\nglobal $b = 0\n{OutdatedMods.Ini}{lines}\n");

		Assert.DoesNotContain(Unexpected, HubProgram.Run("analyze", _mods.Folder).Output);
		Assert.DoesNotContain(Unexpected, _mods.Run("lint", "--json").Output);
	}

	[Fact]
	public void Other_digits_in_a_name_do_not_stop_a_run()
	{
		_mods.Write("odd/mod.ini", $"{OutdatedMods.Ini}[ResourceBodyLoD0]\n[ResourceBodyLoD0LoD１]\n");

		Assert.DoesNotContain(Unexpected, _mods.Run("lod", "--json").Output);
	}

	[Fact]
	public void An_installation_with_a_null_character_in_an_include_can_be_used()
	{
		File.AppendAllText(Path.Combine(_mods.Install, "d3dx.ini"), "include = libr\0ary.ini\n");

		Assert.DoesNotContain(RunReport.Read(_mods.Run("lint", "--json").Output), message => message.Level == ReportLevel.Error);
	}

	private static string Unexpected => $"{(int)MessageCode.UnexpectedFailure}";
}
