using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class ModSelectionTests : IDisposable
{
	private readonly OutdatedMods _mods = new("One/mod.ini", "Two/mod.ini", "Three/mod.ini");

	public void Dispose() => _mods.Dispose();

	[Fact]
	public void Only_the_named_mods_are_updated()
	{
		_mods.Run("hash", "--mod", "One/mod.ini", "--mod=Two/mod.ini");

		Assert.Equal((true, true, false), Updated());
	}

	[Fact]
	public void A_name_may_use_the_separators_of_windows()
	{
		_mods.Run("hash", "--mod", @"One\mod.ini");

		Assert.Equal((true, false, false), Updated());
	}

	[Fact]
	public void A_name_may_have_an_equals_sign()
	{
		using var mods = new OutdatedMods("Vega=Red/mod.ini");

		mods.Run("hash", "--mod=Vega=Red/mod.ini");

		Assert.True(mods.IsUpdated("Vega=Red/mod.ini"));
	}

	[Fact]
	public void A_name_that_no_mod_has_is_reported_and_the_others_run()
	{
		var run = _mods.Run("hash", "--mod", "Four/mod.ini", "--mod", "One/mod.ini", "--json");

		Assert.Equal(0, run.ExitCode);
		Assert.Contains(RunReport.Read(run.Output), message => message.Code == MessageCode.ModNotFound);
		Assert.Equal((true, false, false), Updated());
	}

	[Fact]
	public void When_no_name_fits_nothing_is_updated()
	{
		_mods.Run("hash", "--mod", "Four/mod.ini");

		Assert.Equal((false, false, false), Updated());
	}

	private (bool One, bool Two, bool Three) Updated() =>
		(_mods.IsUpdated("One/mod.ini"), _mods.IsUpdated("Two/mod.ini"), _mods.IsUpdated("Three/mod.ini"));
}
