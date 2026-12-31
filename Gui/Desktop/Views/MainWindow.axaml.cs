using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.ViewModels.Main;

namespace ZZMI_Hub.Gui.Desktop.Views;

public sealed partial class MainWindow : Window
{
	public const double NarrowWidth = 900;

	private const double HeaderRowSpacing = 12;

	private double _panelWidth = WindowSettings.DefaultPanelWidth;

	public MainWindow()
	{
		InitializeComponent();
		AddHandler(DragDrop.DropEvent, (_, e) => Dropped(e.DataTransfer));
		ShowTools.IsCheckedChanged += (_, _) => Arrange();
		Activated += (_, _) => Reactivated();
		Panels.ColumnDefinitions[0].PropertyChanged += (_, e) =>
		{
			if (e.Property == ColumnDefinition.WidthProperty && !IsNarrow)
				_panelWidth = Panels.ColumnDefinitions[0].Width.Value;
		};
	}

	public bool IsNarrow { get; private set; }

	private void Reactivated()
	{
		if (DataContext is not MainViewModel model)
			return;

		if (model.ShowSettings)
			model.RefreshUserData();
		else
			model.Data.RefreshIfChanged();
	}

	protected override void OnSizeChanged(SizeChangedEventArgs e)
	{
		base.OnSizeChanged(e);
		Fit(e.NewSize.Width);
	}

	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
	{
		base.OnPropertyChanged(change);
		if (change.Property == DataContextProperty)
			Watch(change.OldValue as MainViewModel, change.NewValue as MainViewModel);
	}

	public void Fit(double width)
	{
		IsNarrow = width < NarrowWidth;
		Classes.Set("narrow", IsNarrow);
		NarrowSwitch.IsVisible = IsNarrow;
		Arrange();
		ArrangeHeader();
	}

	private void Arrange()
	{
		var columns = Panels.ColumnDefinitions;
		var tools = !IsNarrow || ShowTools.IsChecked == true;
		var report = !IsNarrow || ShowReport.IsChecked == true;

		columns[0].Width = IsNarrow ? (tools ? GridLength.Star : new GridLength(0)) : new GridLength(_panelWidth);
		columns[2].Width = report ? GridLength.Star : new GridLength(0);
		(ToolsPane.IsVisible, ReportPane.IsVisible, Splitter.IsVisible) = (tools, report, !IsNarrow);
	}

	private void ArrangeHeader()
	{
		Grid.SetRow(PathRow, IsNarrow ? 1 : 0);
		Grid.SetColumn(PathRow, IsNarrow ? 0 : 1);
		Grid.SetColumnSpan(PathRow, IsNarrow ? 4 : 1);

		// A Grid puts its row spacing below an empty row too.
		Header.RowSpacing = IsNarrow ? HeaderRowSpacing : 0;
	}

	private void Watch(MainViewModel? old, MainViewModel? model)
	{
		if (old is not null)
			old.PropertyChanged -= Reported;

		if (model is not null)
			model.PropertyChanged += Reported;
	}

	private void Reported(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName is nameof(MainViewModel.Report) or nameof(MainViewModel.Analysis))
			ShowReport.IsChecked = true;
	}

	public void Restore(WindowSettings settings)
	{
		(Width, Height) = (settings.Width, settings.Height);
		WindowState = settings.Maximized ? WindowState.Maximized : WindowState.Normal;
		_panelWidth = settings.PanelWidth;
		Arrange();
	}

	public void Remember(WindowSettings settings)
	{
		settings.Maximized = WindowState == WindowState.Maximized;
		if (!settings.Maximized)
			(settings.Width, settings.Height) = (Width, Height);

		settings.PanelWidth = _panelWidth;
	}

	public void Dropped(IDataTransfer data)
	{
		if (DataContext is MainViewModel model && data.TryGetFiles() is [var first, ..] && first.TryGetLocalPath() is { } path)
			model.Path = path;
	}
}
