using Avalonia;
using Avalonia.Controls;
using ZZMI_Hub.Gui.ViewModels.Summaries;

namespace ZZMI_Hub.Gui.Desktop.Views.Shared;

public sealed partial class SummaryList : UserControl
{
	public static readonly StyledProperty<IReadOnlyList<SummaryRow>?> RowsProperty =
		AvaloniaProperty.Register<SummaryList, IReadOnlyList<SummaryRow>?>(nameof(Rows));

	public SummaryList() => InitializeComponent();

	public IReadOnlyList<SummaryRow>? Rows
	{
		get => GetValue(RowsProperty);
		set => SetValue(RowsProperty, value);
	}
}
