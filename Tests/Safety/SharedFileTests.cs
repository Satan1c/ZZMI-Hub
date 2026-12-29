using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class SharedFileTests : IDisposable
{
	private readonly OutdatedMods _mods = new("a/mod.ini", "b/mod.ini");

	public SharedFileTests() => _mods.Write("shared.buf", "original");

	private string Buffer => _mods.PathOf("shared.buf");

	public void Dispose() => _mods.Dispose();

	[Fact]
	public void A_file_that_two_mods_share_is_changed_once()
	{
		new StepRun(_mods).ThenAll(StepActions.Append(Buffer)).Commit();

		Assert.Equal("original+", _mods.Read("shared.buf"));
	}

	[Fact]
	public void When_two_mods_write_a_shared_file_differently_the_first_one_wins()
	{
		new StepRun(_mods).ThenAll(mod => mod.Files.WriteShared(Buffer, [(byte)mod.Name[0]])).Commit();

		Assert.Equal("a", _mods.Read("shared.buf"));
	}
}
