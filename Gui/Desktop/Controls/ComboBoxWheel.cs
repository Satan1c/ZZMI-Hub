using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace ZZMI_Hub.Gui.Desktop.Controls;

public static class ComboBoxWheel
{
	private const double Step = 50;

	public static void Register() =>
		InputElement.PointerWheelChangedEvent.AddClassHandler<ComboBox>(Scroll, RoutingStrategies.Tunnel);

	public static void Scroll(ComboBox box, PointerWheelEventArgs e)
	{
		if (box.IsDropDownOpen)
			return;

		e.Handled = true;
		if (box.FindAncestorOfType<ScrollViewer>() is { } scroller)
			scroller.Offset = scroller.Offset.WithY(scroller.Offset.Y - e.Delta.Y * Step);
	}
}
