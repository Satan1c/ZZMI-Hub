using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using ZZMI_Hub.Gui.ViewModels.Results;

namespace ZZMI_Hub.Gui.Desktop.Views.Reports;

public sealed partial class ResultsView : UserControl
{
	// The summary and two whole mods, for system fonts with lines of up to 21 px:
	// Noto Sans needs 158 here, and Noto Sans CJK 160.
	private const double SpaceForResults = 160;

	public ResultsView()
	{
		InitializeComponent();
		Filters.SizeChanged += (_, _) => Fit();
	}

	protected override void OnSizeChanged(SizeChangedEventArgs e)
	{
		base.OnSizeChanged(e);
		Fit();
	}

	protected override void OnDataContextChanged(EventArgs e)
	{
		base.OnDataContextChanged(e);
		Dispatcher.UIThread.Post(ShowStart, DispatcherPriority.Loaded);
	}

	private void Fit()
	{
		var isLow = Filters.DesiredSize.Height + SpaceForResults > Bounds.Height;

		Whole.VerticalScrollBarVisibility = isLow ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
		Results.VerticalScrollBarVisibility = isLow ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
	}

	private void ShowStart()
	{
		UpdateLayout();
		if (Whole.VerticalScrollBarVisibility != ScrollBarVisibility.Auto)
			return;

		var startsAtRows = DataContext is RunReportViewModel { Error: null, ShownRows.Count: > 0 };
		Whole.Offset = startsAtRows && RowsList.TranslatePoint(default, Filters) is { } rows ? new Vector(0, rows.Y) : default;
	}
}
