using CommunityToolkit.Mvvm.ComponentModel;

namespace ZZMI_Hub.Gui.ViewModels.Results;

public sealed partial class ModRow(ModReportViewModel mod, Action<ModRow> toggled) : ObservableObject
{
	public ModReportViewModel Mod { get; } = mod;

	public EntryRow[] Entries { get; } =
		[.. mod.ShownEntries.Select((entry, i) => new EntryRow(entry, i == mod.ShownEntries.Count - 1))];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsOpen))]
	public partial bool IsExpanded { get; set; } = mod.NeedsAttention;

	public bool IsOpen => IsExpanded && Entries.Length > 0;

	partial void OnIsExpandedChanged(bool value) => toggled(this);
}
