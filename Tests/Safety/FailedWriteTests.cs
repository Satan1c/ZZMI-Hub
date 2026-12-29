using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class FailedWriteTests : IDisposable
{
	private readonly OutdatedMods _mods = new("a/mod.ini", "b/mod.ini");

	public FailedWriteTests()
	{
		_mods.Write("a/body.buf", "old");
		_mods.Write("b/body.buf", "old");
	}

	public void Dispose() => _mods.Dispose();

	[Fact]
	public void A_file_that_cannot_be_prepared_is_named_and_only_its_mod_stays()
	{
		_mods.Write("b/blocked", "a file where a folder is needed");

		var result = WriteBoth("a/body.buf", "b/blocked/body.buf");

		AssertNamedAsUnwritable("b/blocked", result);
		Assert.Equal("new", _mods.Read("a/body.buf"));
	}

	[Fact]
	public void A_locked_file_is_named_and_only_its_mod_stays()
	{
		using var _ = StuckFile.Locked(_mods.PathOf("b/body.buf"));

		var result = new StepRun(_mods).ThenAll(StepActions.Edit).Then("b", StepActions.Write(_mods.PathOf("b/body.buf"), "new")).Commit();

		AssertNamedAsUnwritable("b/body.buf", result);
		Assert.Contains(StepActions.EditMark, _mods.Read("a/mod.ini"));
		Assert.Equal((OutdatedMods.Ini, "old"), (_mods.Read("b/mod.ini"), _mods.Read("b/body.buf")));
	}

	[Fact]
	public void When_one_file_cannot_be_replaced_it_is_named_and_a_second_run_finishes_the_rest()
	{
		_mods.Write("b/body.buf", "edited");
		var before = _mods.Files();

		using (StuckFile.Unnoticed(_mods.PathOf("b/body.buf")))
		{
			var failure = Assert.Throws<MessageException>(() => WriteBoth("a/body.buf", "b/body.buf")).Payload;

			Assert.Equal((MessageCode.CouldNotWrite, Path.GetFullPath(_mods.PathOf("b/body.buf"))), (failure.Code, failure.Args.Single()));
			Assert.NotNull(failure.Cause);
		}

		Assert.Equal(("new", "edited"), (_mods.Read("a/body.buf"), _mods.Read("b/body.buf")));
		Assert.DoesNotContain(_mods.Files().Keys, file => file.EndsWith(".tmp", StringComparison.Ordinal));

		WriteBoth("a/body.buf", "b/body.buf");
		Assert.Equal(("new", "new"), (_mods.Read("a/body.buf"), _mods.Read("b/body.buf")));

		HubProgram.Run("restore", _mods.Folder);
		Assert.Equal(before, _mods.Files());
	}

	[Theory]
	[InlineData("b/mod.ini.back")]
	[InlineData("b/new.buf")]
	public void A_folder_in_the_place_of_a_file_is_named_and_only_its_mod_stays(string folder)
	{
		Directory.CreateDirectory(_mods.PathOf(folder));

		var result = new StepRun(_mods).ThenAll(StepActions.Edit).Then("b", StepActions.Write(_mods.PathOf("b/new.buf"), "new")).Commit();

		var refusal = Assert.Single(result.Mods.SelectMany(mod => mod.Report.Entries), entry => entry.Level == ReportLevel.Error);
		Assert.Equal((MessageCode.FileNameTaken, Path.GetFullPath(_mods.PathOf(folder))), (refusal.Code, refusal.Message.Args.Single()));
		Assert.Contains(StepActions.EditMark, _mods.Read("a/mod.ini"));
		Assert.Equal(OutdatedMods.Ini, _mods.Read("b/mod.ini"));
	}

	[Fact]
	public void A_folder_that_cannot_be_written_to_is_named_and_only_its_mod_stays()
	{
		var closed = _mods.PathOf("b");
		using var _ = new ReadOnlyFolder(closed);

		var run = _mods.Run("hash");

		Assert.Equal(2, run.ExitCode);
		Assert.Contains(closed, run.Output);
		Assert.Equal((true, false), (_mods.IsUpdated("a/mod.ini"), _mods.IsUpdated("b/mod.ini")));
	}

	[Fact]
	public void A_file_that_stays_the_same_is_not_written()
	{
		var written = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		File.SetLastWriteTimeUtc(_mods.PathOf("a/body.buf"), written);

		new StepRun(_mods).Then("a", StepActions.Write(_mods.PathOf("a/body.buf"), "old")).Commit();

		Assert.Equal(written, File.GetLastWriteTimeUtc(_mods.PathOf("a/body.buf")));
		Assert.DoesNotContain("a/body.buf.back", _mods.Files().Keys);
	}

	[Fact]
	public void An_edit_that_leaves_a_mod_as_it_was_is_not_reported_as_a_change()
	{
		var result = new StepRun(_mods).Then("a", mod => mod.IniEdited("step", null, MessageCode.NoTools)).Commit();

		Assert.Empty(result.Written);
		Assert.DoesNotContain(result.Mods.SelectMany(mod => mod.Report.Entries), entry => entry.Level == ReportLevel.Change);
	}

	private void AssertNamedAsUnwritable(string file, PipelineResult result)
	{
		var refusal = Assert.Single(result.Mods.SelectMany(mod => mod.Report.Entries), entry => entry.Level == ReportLevel.Error);

		Assert.Equal((MessageCode.CouldNotWrite, Path.GetFullPath(_mods.PathOf(file))), (refusal.Code, refusal.Message.Args.Single()));
		Assert.NotNull(refusal.Message.Cause);
	}

	private PipelineResult WriteBoth(string first, string second) =>
		new StepRun(_mods)
			.Then("a", StepActions.Write(_mods.PathOf(first), "new"))
			.Then("b", StepActions.Write(_mods.PathOf(second), "new"))
			.Commit();
}
