using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Safety.Reads;

[Trait("Area", "Safety")]
public sealed class ReadOnceTests : IDisposable
{
	private const string Active = "Mods/Hair.ini";
	private const string EveryStage = "format,split,texcoord,blend,hash,slotfix,dhash,ttl,lod,lint";

	private readonly OutdatedMods _mods = new();

	public ReadOnceTests() => ModCase.Load("Texcoord/a-buffer-a-disabled-ini-names-is-copied").Input().Write(_mods.Folder);

	public void Dispose() => _mods.Dispose();

	[Fact]
	public void An_analysis_reads_each_ini_once() => AssertReadOnce(() => _mods.Run("analyze"), changesActive: false);

	[Fact]
	public void A_run_that_changes_a_mod_reads_each_ini_once() => AssertReadOnce(() => _mods.Run("fix"), changesActive: true);

	[Fact]
	public void A_run_of_every_stage_reads_each_ini_once() => AssertReadOnce(RunEveryStage, changesActive: true);

	[Fact]
	public void A_run_with_nothing_to_do_reads_each_ini_once()
	{
		_mods.Run("fix");

		AssertReadOnce(() => _mods.Run("fix"), changesActive: false);
	}

	[Fact]
	public void A_restore_reads_no_ini()
	{
		var original = Inis();
		_mods.Run("fix");
		using var listener = new IniListener(_mods.Install);

		HubProgram.Run("restore", _mods.Folder);

		FileSet.AssertEqual(original, Inis());
		Assert.All(original.Keys, ini => Assert.Equal((0, 0), (listener.Reads(ini), listener.Parses(ini))));
	}

	private void RunEveryStage() => HubProgram.Run("run", EveryStage, _mods.Folder, "--data", _mods.Data);

	private void AssertReadOnce(Action run, bool changesActive)
	{
		var before = Inis();
		using var listener = new IniListener(_mods.Install);

		run();

		Assert.Equal(changesActive ? [Active] : [], Inis().ChangedFrom(before).Keys);
		Assert.Equal(1, listener.Parses(Active));
		Assert.All(before.Keys, ini => Assert.InRange(listener.Parses(ini), 0, 1));
		Assert.All(before.Keys, ini => Assert.InRange(listener.Reads(ini), 0, 1));
	}

	private FileSet Inis() => FileSet.Read(_mods.Install).Without(path => !path.EndsWith(".ini", StringComparison.Ordinal));
}
