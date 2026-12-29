using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace ZZMI_Hub.Gui.ViewModels.Results;

public sealed class ReportRows : ObservableCollection<object>
{
	public ReportRows(IEnumerable<ModReportViewModel> mods)
	{
		foreach (var mod in mods)
			Append(new ModRow(mod, Toggle));
	}

	private List<object> Rows => (List<object>)Items;

	private void Append(ModRow mod)
	{
		Rows.Add(mod);
		if (mod.IsOpen)
			Rows.AddRange(mod.Entries);
	}

	private void Toggle(ModRow mod)
	{
		if (mod.Entries.Length == 0)
			return;

		var first = IndexOf(mod) + 1;
		if (mod.IsExpanded)
			Rows.InsertRange(first, mod.Entries);
		else
			Rows.RemoveRange(first, mod.Entries.Length);

		var action = mod.IsExpanded ? NotifyCollectionChangedAction.Add : NotifyCollectionChangedAction.Remove;
		OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
		OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
		OnCollectionChanged(new NotifyCollectionChangedEventArgs(action, mod.Entries, first));
	}
}
