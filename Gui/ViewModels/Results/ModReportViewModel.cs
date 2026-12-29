using CommunityToolkit.Mvvm.ComponentModel;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Results;

public sealed class ModReportViewModel(ApiModReport mod, string root, Action<string>? reveal = null) : ObservableObject
{
	public string Name { get; } = Paths.Relative(root, mod.Path);

	public IniFolder Folder { get; } = new(mod.Path, reveal);

	public IReadOnlyList<EntryViewModel> Entries { get; } = EntryViewModel.Collapsed(mod.Entries).ToList();

	public IReadOnlyList<EntryViewModel> ShownEntries { get => field ?? Entries; private set; }

	public int Changes => Count(ReportLevel.Change);

	public int Warnings => Count(ReportLevel.Warning);

	public int Errors => Count(ReportLevel.Error);

	public bool NeedsAttention => Warnings + Errors > 0;

	public bool IsQuiet => Changes + Warnings + Errors == 0;

	public string Counts => Paths.Join(Plural(Changes, "change"), Plural(Warnings, "warning"), Plural(Errors, "error")) is { Length: > 0 } counts
		? counts
		: "nothing to do";

	public int Count(ReportLevel level) => Entries.Where(e => e.Level == level).Sum(e => e.Count);

	public void Filter(Func<EntryViewModel, bool> keep)
	{
		ShownEntries = [.. Entries.Where(keep)];
		OnPropertyChanged(nameof(ShownEntries));
	}

	private static string? Plural(int count, string noun) => count switch
	{
		0 => null,
		1 => $"1 {noun}",
		_ => $"{count} {noun}s",
	};
}
