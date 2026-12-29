using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class UnchosenIniTests : IDisposable
{
	private const string UnusedResource = "\n[ResourceUnused]\nfilename = unused.dds\n";

	private readonly OutdatedMods _mods = new();

	public void Dispose() => _mods.Dispose();

	[Theory]
	[InlineData("a-copy-that-cannot-see-its-commands-moves-to-the-mod", "Far.ini")]
	[InlineData("the-authors-ini-of-a-level-takes-its-copies", "Far.ini")]
	[InlineData("a-list-of-another-ini-is-copied-next-to-it", "Buffers.ini")]
	public void A_mod_whose_overrides_belong_to_an_unchosen_ini_stays_as_it_is(string lodCase, string unchosen)
	{
		ModCase.Load("Lod/" + lodCase).Input().Write(_mods.Folder);

		AssertStays("lod", unchosen);
	}

	[Fact]
	public void No_override_moves_to_an_unchosen_ini_of_its_level()
	{
		ModCase.Load("Lod/copies-of-an-earlier-run-move-to-the-inis-of-their-levels").Input().Write(_mods.Folder);
		_mods.Write("Mod LoD1.ini", "namespace = Tova\n");

		AssertStays("lod", unchosen: "Mod LoD1.ini", "--separate-inis");
	}

	[Fact]
	public void Textures_that_an_unchosen_ini_uses_keep_their_names()
	{
		ModCase.Load("SlotFix/misnamed-light-and-material-maps-are-renamed").Input().Write(_mods.Folder);
		var own = _mods.Read("mod.ini");
		File.Delete(_mods.PathOf("mod.ini"));
		_mods.Write("Mod.ini", "namespace = Vega\n" + own);
		_mods.Write("Other.ini", "namespace = Vega\n[CommandListOther]\nResource\\ZZMI\\LightMap = ref ResourceBodyAMaterialMap\n");

		AssertStays("slotfix", unchosen: "Other.ini");
	}

	[Fact]
	public void An_unchosen_ini_that_needs_no_change_of_the_mod_does_not_stop_its_repair()
	{
		_mods.Write("Before.ini", OutdatedMods.Ini + UnusedResource);
		_mods.Write("Mod.ini", OutdatedMods.Ini + UnusedResource);
		var before = _mods.Read("Before.ini");

		Run("format,hash");

		Assert.True(_mods.IsUpdated("Mod.ini"));
		Assert.Equal(before, _mods.Read("Before.ini"));
	}

	private void AssertStays(string tools, string unchosen, params string[] options)
	{
		var before = _mods.Files();

		var run = Run(tools, options);

		Assert.Equal(2, run.ExitCode);
		Assert.Contains(unchosen, run.Output);
		FileSet.AssertEqual(before, _mods.Files());
	}

	private RunOutcome Run(string tools, params string[] options) =>
		HubProgram.Run(["run", tools, _mods.Folder, "--data", _mods.Data, "--mod", "Mod.ini", .. options]);
}
