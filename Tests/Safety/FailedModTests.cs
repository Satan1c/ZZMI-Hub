using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class FailedModTests : IDisposable
{
	private const string Original = "original";
	private const string Peer = "namespace = Shared\n[CommandListShared]\n";

	private readonly OutdatedMods _mods = new();

	private string Buffer => _mods.PathOf("shared.buf");

	public FailedModTests()
	{
		_mods.Write("shared.buf", Original);
		_mods.Write("a/mod.ini", Peer);
		_mods.Write("b/mod.ini", "[ResourceB]\n");
		_mods.Write("c/mod.ini", "[ResourceC]\n");
		_mods.Write("d/mod.ini", "namespace = Shared\n[ResourceD]\n");
		_mods.Write("e/mod.ini", "[ResourceE]\n");
	}

	public void Dispose() => _mods.Dispose();

	[Fact]
	public void A_failed_mod_keeps_its_files_and_the_others_are_changed()
	{
		var result = new StepRun(_mods)
			.Then("a", StepActions.Edit).Then("a", StepActions.Write(Buffer, "changed")).Then("a", StepActions.Fail)
			.Then("b", StepActions.Edit)
			.Commit();

		Assert.Equal(Peer, _mods.Read("a/mod.ini"));
		Assert.Equal(Original, _mods.Read("shared.buf"));
		Assert.True(IsEdited("b"));
		Assert.Equal(["a"], LeftAlone(result));
	}

	[Fact]
	public void An_unexpected_failure_keeps_its_cause_out_of_the_text()
	{
		var result = new StepRun(_mods).Then("a", StepActions.Fail).Commit();

		var failure = result.Mods.SelectMany(mod => mod.Report.Entries).Single(entry => entry.Level == ReportLevel.Error).Message;

		Assert.Equal(MessageCode.UnexpectedFailure, failure.Code);
		Assert.Equal("System.IO.InvalidDataException: bad data", failure.Args.Single());
		Assert.Contains(nameof(StepActions.Fail), failure.Exception!.StackTrace);
		Assert.DoesNotContain(nameof(InvalidDataException), Language.English.Sentence(failure));
	}

	[Fact]
	public void Mods_built_on_the_changes_of_a_failed_one_are_left_alone_with_it()
	{
		var before = _mods.Files();

		var result = new StepRun(_mods)
			.Then("a", StepActions.Write(Buffer, "changed"))
			.Then("b", StepActions.Append(Buffer)).Then("b", StepActions.Edit)
			.Then("c", StepActions.Append(Buffer)).Then("c", StepActions.Edit)
			.Then("d", StepActions.EditPeerSection).Then("d", StepActions.Fail)
			.Then("e", StepActions.Edit)
			.Commit();

		Assert.Equal(["a", "b", "c", "d"], LeftAlone(result));
		Assert.Equal(Original, _mods.Read("shared.buf"));
		Assert.Equal(before["b/mod.ini"], _mods.Files()["b/mod.ini"]);
		Assert.True(IsEdited("e"));
	}

	[Fact]
	public void A_mod_that_read_dropped_changes_is_left_alone_even_when_it_changes_later()
	{
		var result = new StepRun(_mods)
			.Then("a", StepActions.Write(Buffer, "changed"))
			.Then("b", StepActions.Read(Buffer))
			.Then("d", StepActions.EditPeerSection).Then("d", StepActions.Fail)
			.ThenWhenAllAreDone()
			.Then("b", StepActions.Edit)
			.Commit();

		Assert.Contains("b", LeftAlone(result));
		Assert.False(IsEdited("b"));
	}

	[Fact]
	public void A_mod_that_read_a_file_nobody_changed_is_changed_all_the_same()
	{
		new StepRun(_mods)
			.Then("a", StepActions.Write(Buffer, Original))
			.Then("b", StepActions.Read(Buffer))
			.Then("d", StepActions.EditPeerSection).Then("d", StepActions.Fail)
			.ThenWhenAllAreDone()
			.Then("b", StepActions.Edit)
			.Commit();

		Assert.True(IsEdited("b"));
	}

	[Fact]
	public void A_mod_that_used_a_changed_section_of_a_dropped_one_is_left_alone()
	{
		_mods.Write("b/mod.ini", "namespace = Shared\n[ResourceB]\n");

		var result = new StepRun(_mods)
			.Then("a", StepActions.Edit)
			.Then("b", StepActions.ReadPeerSection)
			.Then("d", StepActions.EditPeerSection).Then("d", StepActions.Fail)
			.ThenWhenAllAreDone()
			.Then("b", StepActions.Edit)
			.Commit();

		Assert.Contains("b", LeftAlone(result));
		Assert.False(IsEdited("b"));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void A_mod_that_used_what_another_one_had_looked_up_in_a_dropped_one_is_left_alone(bool ofWholeNamespace)
	{
		_mods.Write("b/mod.ini", "namespace = Other\n[ResourceB]\n");
		_mods.Write("c/mod.ini", "namespace = Other\n[TextureOverrideC]\nhash = 12345678\nrun = CommandList\\Shared\\Shared\n");

		var result = new StepRun(_mods)
			.Then("a", StepActions.Edit)
			.Then("b", mod => LookUp(mod.NamespaceGroup.Single(other => other != mod)))
			.Then("c", LookUp).Then("c", StepActions.Edit)
			.ThenWhenAllAreDone()
			.Then("a", StepActions.Fail)
			.Commit();

		Assert.Equal(["a", "b", "c"], LeftAlone(result));
		Assert.False(IsEdited("c"));

		void LookUp(ModContext mod) => _ = ofWholeNamespace ? mod.NamespaceCache.Overrides : mod.NamespaceAnalysis.Overrides;
	}

	[Fact]
	public void A_mod_that_relied_on_what_the_whole_library_uses_is_left_alone_with_a_dropped_one()
	{
		var result = new StepRun(_mods)
			.Then("a", StepActions.Edit)
			.Then("b", mod => mod.Workspace.NoteReadOfAll())
			.Then("d", StepActions.EditPeerSection).Then("d", StepActions.Fail)
			.ThenWhenAllAreDone()
			.Then("b", StepActions.Edit).Then("c", StepActions.Edit)
			.Commit();

		Assert.Contains("b", LeftAlone(result));
		Assert.False(IsEdited("b"));
		Assert.True(IsEdited("c"));
	}

	[Fact]
	public void A_mod_that_read_all_namespaces_is_left_alone_with_a_dropped_change()
	{
		var result = new StepRun(_mods)
			.Then("a", StepActions.Edit)
			.Then("b", mod => mod.Workspace.ReadNamespaces()).Then("b", StepActions.Edit)
			.ThenWhenAllAreDone()
			.Then("a", StepActions.Fail)
			.Commit();

		Assert.Equal(["a", "b"], LeftAlone(result));
		Assert.False(IsEdited("b"));
	}

	[Fact]
	public void A_mod_that_looked_at_the_whole_library_before_a_dropped_change_is_changed()
	{
		var result = new StepRun(_mods)
			.Then("b", mod => mod.Workspace.NoteReadOfAll()).Then("b", StepActions.Edit)
			.ThenWhenAllAreDone()
			.Then("a", StepActions.Edit).Then("a", StepActions.Fail)
			.Commit();

		Assert.Equal(["a"], LeftAlone(result));
		Assert.True(IsEdited("b"));
	}

	[Fact]
	public void A_mod_that_changed_a_section_of_one_that_fails_later_is_left_alone()
	{
		var result = new StepRun(_mods)
			.Then("d", StepActions.EditPeerSection).Then("d", StepActions.Edit)
			.ThenWhenAllAreDone()
			.Then("a", StepActions.Fail)
			.Commit();

		Assert.Equal(["a", "d"], LeftAlone(result));
		Assert.False(IsEdited("d"));
	}

	[Fact]
	public void A_mod_that_used_a_section_of_one_that_failed_unchanged_is_changed()
	{
		new StepRun(_mods)
			.Then("a", StepActions.Fail)
			.Then("d", StepActions.ReadPeerSection).Then("d", StepActions.Edit)
			.Commit();

		Assert.True(IsEdited("d"));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void The_mods_after_a_failed_one_see_it_as_it_is_on_disk(bool namespaceChanged)
	{
		var found = false;

		new StepRun(_mods)
			.Then("a", namespaceChanged ? StepActions.ChangeNamespace : StepActions.RemoveSections).Then("a", StepActions.Fail)
			.Then("d", mod => found = mod.ResolveSection("CommandListShared") is not null)
			.Commit();

		Assert.True(found);
	}

	[Fact]
	public void A_cancelled_run_changes_nothing()
	{
		var before = _mods.Files();
		var run = new StepRun(_mods).Then("a", StepActions.Edit).Then("b", _ => throw new OperationCanceledException());

		Assert.Throws<OperationCanceledException>(run.Commit);

		Assert.Equal(before, _mods.Files());
	}

	private bool IsEdited(string mod) => _mods.Read(mod + "/mod.ini").Contains(StepActions.EditMark);

	private static IEnumerable<string> LeftAlone(PipelineResult result) =>
		result.Mods.Where(mod => mod.Report.Entries.Any(entry => entry.Level == ReportLevel.Error)).Select(mod => mod.Name[..1]);
}
