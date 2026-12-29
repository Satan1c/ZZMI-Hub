using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ZZMI_Hub.Gui.ViewModels.Tools;

namespace ZZMI_Hub.Gui.Desktop.Views.Tools;

public sealed partial class MappingEditor : UserControl
{
	public MappingEditor()
	{
		InitializeComponent();
		PairList.AddHandler(KeyDownEvent, (_, e) => KeyPressed(e), RoutingStrategies.Tunnel);
	}

	private List<TextBox> Boxes => [.. PairList.GetVisualDescendants().OfType<TextBox>().Where(b => b.Classes.Contains("pair"))];

	internal void KeyPressed(KeyEventArgs e)
	{
		if (e.Source is not TextBox box || DataContext is not MappingOptionViewModel mapping)
			return;

		var boxes = Boxes;
		var at = boxes.IndexOf(box);
		var separator = e.Key is Key.Space or Key.Enter || (e.Key == Key.Tab && e.KeyModifiers == KeyModifiers.None);
		if (separator)
		{
			e.Handled = true;
			if (at == boxes.Count - 1)
				mapping.AddPair();

			// The text boxes of a new pair exist only after the next layout pass.
			Dispatcher.UIThread.Post(() => Focus(at + 1), DispatcherPriority.Loaded);
		}
		else if (e.Key == Key.Back && string.IsNullOrEmpty(box.Text) && at > 0)
		{
			e.Handled = true;
			Focus(at - 1);
		}
	}

	private void Focus(int index)
	{
		var boxes = Boxes;
		if (index < boxes.Count)
			boxes[index].Focus(NavigationMethod.Tab);
	}
}
