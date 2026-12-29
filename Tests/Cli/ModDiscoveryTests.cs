using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class ModDiscoveryTests
{
	[Theory]
	[InlineData("d3dx.ini")]
	[InlineData("D3DX_USER.ini")]
	[InlineData("a/desktop.ini")]
	[InlineData("a/disabled mod.ini")]
	[InlineData("a/mod.initial")]
	[InlineData("a/mod.txt")]
	public void A_file_that_the_loader_does_not_take_for_a_mod_is_left_alone(string file)
	{
		using var mods = new OutdatedMods("a/mod.ini", file);

		mods.Run("hash");

		Assert.True(mods.IsUpdated("a/mod.ini"));
		Assert.False(mods.IsUpdated(file));
	}

	[Fact]
	public void The_ending_of_an_ini_may_be_in_capitals()
	{
		using var mods = new OutdatedMods("deep/inside/MOD.INI");

		mods.Run("hash");

		Assert.True(mods.IsUpdated("deep/inside/MOD.INI"));
	}

	[Fact]
	public void A_folder_that_cannot_be_opened_is_passed_over()
	{
		using var mods = new OutdatedMods("a/mod.ini", "closed/mod.ini");
		using var closed = new UnlistableFolder(mods.PathOf("closed"));

		var run = mods.Run("hash");

		Assert.Equal(0, run.ExitCode);
		Assert.True(mods.IsUpdated("a/mod.ini"));
	}
}
