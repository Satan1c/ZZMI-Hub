using System.ComponentModel;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Main;

[Trait("Area", "Gui")]
public sealed class RunTests : IDisposable
{
	private readonly Hub _hub = new("hash");

	public void Dispose() => _hub.Dispose();

	[Fact]
	public async Task A_run_fixes_the_mod_and_shows_its_report()
	{
		var ini = _hub.AddMod("Vega");
		await _hub.Choose(_hub.Mods);

		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Contains(SampleMod.CurrentHash, File.ReadAllText(ini));
		Assert.Equal(ReportPage.Results, _hub.Model.Page);
		var mod = Assert.Single(_hub.Model.Report!.Mods);
		Assert.Contains((int)MessageCode.HashUpdated, mod.Entries.Select(e => e.Code));
		Assert.False(_hub.Model.IsBusy);
	}

	[Fact]
	public async Task A_run_after_an_analysis_shows_its_results()
	{
		_hub.AddMod("Vega");
		await _hub.Choose(_hub.Mods);
		await _hub.Model.AnalyzeCommand.ExecuteAsync(null);

		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Equal(ReportPage.Results, _hub.Model.Page);
	}

	[Fact]
	public async Task Without_a_file_manager_opening_a_folder_says_so()
	{
		_hub.AddMod("Vega");
		await _hub.Choose(_hub.Mods);
		_hub.Reveal = _ => throw new Win32Exception("no such file");
		await _hub.Model.RunCommand.ExecuteAsync(null);

		_hub.Model.Report!.Mods.Single().Folder.OpenCommand.Execute(null);

		Assert.Contains("no such file", _hub.Model.Status);
	}

	[Fact]
	public async Task Restore_brings_back_the_original_files()
	{
		var ini = _hub.AddMod("Vega");
		var original = File.ReadAllText(ini);
		await _hub.Choose(_hub.Mods);
		await _hub.Model.RunCommand.ExecuteAsync(null);

		await _hub.Model.RestoreCommand.ExecuteAsync(null);

		Assert.Equal(original, File.ReadAllText(ini));
		Assert.StartsWith(Wording.Of(MessageCode.FilesRestored, "1", _hub.Mods), _hub.Model.Status);
	}

	[Fact]
	public async Task A_partial_restore_starts_with_the_count()
	{
		var held = _hub.AddMod("Held");
		_hub.AddMod("Free");
		await _hub.Choose(_hub.Mods);
		await _hub.Model.RunCommand.ExecuteAsync(null);

		using (FixedFile.Hold(held))
			await _hub.Model.RestoreCommand.ExecuteAsync(null);

		Assert.StartsWith(Wording.Of(MessageCode.FilesRestored, "1", _hub.Mods), _hub.Model.Status);
		Assert.Contains("Held", _hub.Model.Status);
	}

	[Fact]
	public async Task Restore_without_backups_says_there_is_nothing_to_restore()
	{
		_hub.AddMod("Vega");
		await _hub.Choose(_hub.Mods);

		await _hub.Model.RestoreCommand.ExecuteAsync(null);

		Assert.Equal(Wording.Of(MessageCode.NothingToRestore, _hub.Mods), _hub.Model.Status);
	}

	[Fact]
	public async Task Restore_says_that_it_left_backups_that_no_fix_used()
	{
		File.WriteAllText(_hub.AddMod("Vega") + BackupStore.Extension, "the author's");
		await _hub.Choose(_hub.Mods);

		await _hub.Model.RestoreCommand.ExecuteAsync(null);

		Assert.Equal(Wording.Of(MessageCode.NothingRestored, "1", _hub.Mods), _hub.Model.Status);
	}

	[Fact]
	public async Task A_dry_run_reports_the_changes_and_writes_nothing()
	{
		var ini = _hub.AddMod("Vega");
		await _hub.Choose(_hub.Mods);
		_hub.Model.DryRun = true;

		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Contains(SampleMod.OldHash, File.ReadAllText(ini));
		Assert.Contains((int)MessageCode.HashUpdated, _hub.Model.Report!.Mods.Single().Entries.Select(e => e.Code));
		Assert.Equal(Wording.Of(MessageCode.RunDryRun, "1"), _hub.Model.Status);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task Originals_are_kept_only_with_backups_on(bool backup)
	{
		var ini = _hub.AddMod("Vega");
		await _hub.Choose(_hub.Mods);
		_hub.Model.Backup = backup;

		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Equal(backup, File.Exists(ini + BackupStore.Extension));
	}

	[Fact]
	public async Task Refreshing_backups_replaces_old_ones_for_one_run()
	{
		var ini = _hub.AddMod("Vega");
		var original = File.ReadAllText(ini);
		File.WriteAllText(ini + BackupStore.Extension, "stale");
		await _hub.Choose(_hub.Mods);
		_hub.Model.RefreshBackups = true;

		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Equal(original, File.ReadAllText(ini + BackupStore.Extension));
		Assert.False(_hub.Model.RefreshBackups);
	}

	[Fact]
	public async Task A_run_that_fails_also_ends_the_refreshing_of_backups()
	{
		await _hub.Choose(_hub.PathOf("missing"));
		_hub.Model.RefreshBackups = true;

		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.False(_hub.Model.RefreshBackups);
	}

	[Fact]
	public async Task Only_the_ticked_mods_are_fixed()
	{
		var chosen = _hub.AddMod("Chosen");
		var other = _hub.AddMod("Other");
		await _hub.Choose(_hub.Mods);
		_hub.Untick("Other");

		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Contains(SampleMod.CurrentHash, File.ReadAllText(chosen));
		Assert.Contains(SampleMod.OldHash, File.ReadAllText(other));
		Assert.Contains("Other", Assert.Single(_hub.Model.Report!.NotRun));
	}

	[Fact]
	public async Task A_disabled_mod_is_fixed_only_on_request()
	{
		var disabled = Hub.Disable(_hub.AddMod("Vega"));
		await _hub.Choose(_hub.Mods);
		Assert.False(_hub.Model.Mods.HasMods);

		_hub.Model.IncludeDisabled = true;
		await _hub.Model.ResourcesRefresh;
		Assert.True(_hub.Model.Mods.HasMods);
		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Contains(SampleMod.CurrentHash, File.ReadAllText(disabled));
	}

	[Fact]
	public async Task A_run_on_a_missing_folder_says_what_is_missing()
	{
		var missing = _hub.PathOf("missing");
		await _hub.Choose(missing);

		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Contains(missing, _hub.Model.Status);
		Assert.False(_hub.Model.IsBusy);
	}

	[Fact]
	public async Task A_mod_that_cannot_be_read_is_reported_and_the_others_are_fixed()
	{
		var locked = _hub.AddMod("Locked");
		var fine = _hub.AddMod("Fine");
		await _hub.Choose(_hub.Mods);

		using (new LockedFile(locked))
			await _hub.Model.RunCommand.ExecuteAsync(null);

		var report = _hub.Model.Report!.Mods.Single(m => m.Name.StartsWith("Locked", StringComparison.Ordinal));
		Assert.Contains((int)MessageCode.ModSkippedUnreadable, report.Entries.Select(e => e.Code));
		Assert.Contains(SampleMod.CurrentHash, File.ReadAllText(fine));
	}

	[Fact]
	public async Task A_failed_restore_names_the_file()
	{
		var ini = _hub.AddMod("Vega");
		await _hub.Choose(_hub.Mods);
		await _hub.Model.RunCommand.ExecuteAsync(null);

		using (FixedFile.Hold(ini))
			await _hub.Model.RestoreCommand.ExecuteAsync(null);

		Assert.Contains(SampleMod.FileName, _hub.Model.Status);
		Assert.False(_hub.Model.IsBusy);
	}

	[Fact]
	public async Task Runs_wait_for_a_path_and_a_ticked_tool()
	{
		var run = _hub.Model.RunCommand;
		Assert.False(run.CanExecute(null));

		await _hub.Choose(_hub.Mods);
		Assert.True(run.CanExecute(null));

		_hub.Model.Selection.Tools.Single(t => t.IsSelected).IsSelected = false;
		Assert.False(run.CanExecute(null));
		Assert.True(_hub.Model.RestoreCommand.CanExecute(null));
	}

	[Fact]
	public async Task Runs_and_analyses_wait_for_a_ticked_mod()
	{
		_hub.AddMod("Vega");
		await _hub.Choose(_hub.Mods);
		var (run, analyze) = (new CommandButton(_hub.Model.RunCommand), new CommandButton(_hub.Model.AnalyzeCommand));

		_hub.Model.Mods.SelectNoneCommand.Execute(null);
		Assert.Equal((false, false), (run.IsEnabled, analyze.IsEnabled));

		_hub.Model.Mods.SelectAllCommand.Execute(null);
		Assert.Equal((true, true), (run.IsEnabled, analyze.IsEnabled));
	}

	[Fact]
	public async Task Nothing_else_starts_during_a_run()
	{
		_hub.AddMod("Vega");
		await _hub.Choose(_hub.Mods);
		var analyze = new CommandButton(_hub.Model.AnalyzeCommand);

		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Equal([false, true], analyze.Changes);
		Assert.True(_hub.Model.RunCommand.CanExecute(null));
	}

	[Fact]
	public async Task The_filters_of_a_report_stay_for_the_next_run()
	{
		_hub.AddMod("Vega");
		await _hub.Choose(_hub.Mods);
		await _hub.Model.RunCommand.ExecuteAsync(null);
		_hub.Model.Report!.ShowQuiet = true;
		_hub.Model.Report.Search = "vega";

		await _hub.Model.RunCommand.ExecuteAsync(null);

		Assert.Equal((true, "vega"), (_hub.Model.Report.ShowQuiet, _hub.Model.Report.Search));
	}
}
