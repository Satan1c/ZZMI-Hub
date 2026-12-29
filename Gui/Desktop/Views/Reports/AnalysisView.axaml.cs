using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using ZZMI_Hub.Gui.ViewModels.Analysis;
using ZZMI_Hub.Gui.ViewModels.Analysis.Variables;

namespace ZZMI_Hub.Gui.Desktop.Views.Reports;

public sealed partial class AnalysisView : UserControl
{
	private const double ColumnsGap = 48;
	private const double PanelSlack = 56;
	private const double StatesSlack = 1;

	private AnalysisViewModel? _followed;

	public AnalysisView()
	{
		InitializeComponent();
		Loaded += (_, _) => SendBudgets();
		SizeChanged += (_, _) => SendBudgets();
		DataContextChanged += (_, _) =>
		{
			Follow(DataContext as AnalysisViewModel);
			SendBudgets();
		};
		ActualThemeVariantChanged += (_, _) => SendBudgets();
		// A change of theme or font swaps resources without changing the theme variant.
		ResourcesChanged += (_, _) => SendBudgets();
	}

	private void Follow(AnalysisViewModel? view)
	{
		if (_followed is not null)
			_followed.PropertyChanged -= OnAnalysisChanged;

		_followed = view;
		if (view is not null)
			view.PropertyChanged += OnAnalysisChanged;
	}

	private void OnAnalysisChanged(object? sender, PropertyChangedEventArgs change)
	{
		if (change.PropertyName == nameof(AnalysisViewModel.CompactValues))
			SendBudgets();
	}

	private void SendBudgets()
	{
		if (DataContext is not AnalysisViewModel view || Bounds.Width <= 0)
			return;

		var advance = Advance(ActualThemeVariant);
		if (advance <= 0)
			return;

		var chars = (Bounds.Width - PanelSlack - ColumnsGap) / advance;
		foreach (var mod in view.Shown.Where(m => m.HasVariables))
		{
			var budgets = VariableBudgets.For(chars, mod.VariableColumns);
			mod.SetVariableBudgets(budgets with { StatesWidth = budgets.States * advance + StatesSlack });
		}
	}

	private static double Advance(ThemeVariant variant)
	{
		// Only TryGetResource also searches the merged dictionary that holds the resources of the theme.
		var resources = Application.Current?.Resources;
		if (resources is null
			|| !resources.TryGetResource("Hub.Font.Code", variant, out var family) || family is not FontFamily font
			|| !resources.TryGetResource("Hub.Size.Code", variant, out var size) || size is not double points
			|| !resources.TryGetResource("Hub.Weight.Code", variant, out var weight) || weight is not FontWeight bold)
			return 0;

		var text = new FormattedText(
			"mmmmmmmmmm", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
			new Typeface(font, FontStyle.Normal, bold), points, Brushes.Black);
		return text.WidthIncludingTrailingWhitespace / 10;
	}
}
