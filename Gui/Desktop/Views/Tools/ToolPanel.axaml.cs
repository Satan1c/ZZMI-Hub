using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Gui.ViewModels.Tools;

namespace ZZMI_Hub.Gui.Desktop.Views.Tools;

public sealed partial class ToolPanel : UserControl
{
	private MainViewModel? _model;

	public ToolPanel()
	{
		InitializeComponent();
		AddHandler(GotFocusEvent, (_, e) => Explain(e.Source, e.NavigationMethod == NavigationMethod.Tab), RoutingStrategies.Bubble);
		AddHandler(LostFocusEvent, (_, e) => Explain(e.Source, false), RoutingStrategies.Bubble);
	}

	protected override void OnDataContextChanged(EventArgs e)
	{
		base.OnDataContextChanged(e);
		if (_model is not null)
			_model.Selection.OptionsOpened -= Reveal;

		_model = DataContext as MainViewModel;
		if (_model is not null)
			_model.Selection.OptionsOpened += Reveal;
	}

	public void Reveal(ToolOptionsViewModel section) =>
		Dispatcher.UIThread.Post(() => Sections.ContainerFromItem(section)?.BringIntoView(), DispatcherPriority.Loaded);

	public static void Explain(object? source, bool show)
	{
		if (source is ToggleButton { Classes: var classes } tool && classes.Contains("tool"))
			ToolTip.SetIsOpen(tool, show);
	}
}
