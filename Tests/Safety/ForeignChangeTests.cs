using System.Text;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class ForeignChangeTests : IDisposable
{
	private const string Mod = "a/mod.ini";
	private const string Longer = OutdatedMods.Ini + "; a line of somebody else\n";

	private static readonly string SameLength = OutdatedMods.Ini.Replace("skip", "SKIP", StringComparison.Ordinal);

	private readonly OutdatedMods _mods = new(Mod);

	public static TheoryData<string, long> Changes => new()
	{
		{ Longer, 0 },
		{ Longer, TimeSpan.TicksPerMinute },
		{ SameLength, 1 },
		{ SameLength, TimeSpan.TicksPerMinute },
	};

	public void Dispose() => _mods.Dispose();

	[Theory]
	[MemberData(nameof(Changes))]
	public void What_somebody_else_wrote_during_the_run_comes_back_with_a_restore(string theirs, long ticksLater)
	{
		new StepRun(_mods).ThenAll(StepActions.Edit).ThenAll(_ => WriteTheirs(theirs, ticksLater)).Commit();
		Assert.Contains(StepActions.EditMark, _mods.Read(Mod));

		HubProgram.Run("restore", _mods.Folder);

		Assert.Equal(theirs, _mods.Read(Mod));
	}

	[Theory]
	[MemberData(nameof(Changes))]
	public void A_change_by_somebody_else_after_the_check_is_noticed(string theirs, long ticksLater)
	{
		var files = new ModFiles(_mods.Folder);
		files.Write(_mods.PathOf(Mod), Encoding.UTF8.GetBytes(OutdatedMods.Ini));
		Assert.Empty(files.Changed);

		WriteTheirs(theirs, ticksLater);
		files.Commit(new BackupStore());

		Assert.Equal((OutdatedMods.Ini, theirs), (_mods.Read(Mod), _mods.Read(Mod + BackupStore.Extension)));
	}

	private void WriteTheirs(string text, long ticksLater)
	{
		var original = File.GetLastWriteTimeUtc(_mods.PathOf(Mod));

		_mods.Write(Mod, text);
		File.SetLastWriteTimeUtc(_mods.PathOf(Mod), original.AddTicks(ticksLater));
	}
}
