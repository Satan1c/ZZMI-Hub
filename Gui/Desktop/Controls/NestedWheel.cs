using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace ZZMI_Hub.Gui.Desktop.Controls;

public static class NestedWheel
{
	public static void Register() =>
		InputElement.PointerWheelChangedEvent.AddClassHandler<ScrollViewer>(Keep);

	public static void Keep(ScrollViewer scroller, PointerWheelEventArgs e)
	{
		var nested = scroller.GetVisualParent()?.FindAncestorOfType<ScrollViewer>() is not null;

		if (Captures(nested, e.Delta, scroller.Extent, scroller.Viewport))
			e.Handled = true;
	}

	public static bool Captures(bool nested, Vector delta, Size extent, Size viewport) =>
		nested && (Overflows(delta.Y, extent.Height, viewport.Height) || Overflows(delta.X, extent.Width, viewport.Width));

	static bool Overflows(double delta, double extent, double viewport) =>
		delta != 0 && extent > viewport;
}
