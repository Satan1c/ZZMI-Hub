using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.VisualTree;
using ZZMI_Hub.Gui.ViewModels.Results;

namespace ZZMI_Hub.Gui.Desktop.Views.Reports;

public sealed class RowList : ItemsControl
{
	private const double RowsNearTheScreen = 0.5;

	static RowList()
	{
		ItemsPanelProperty.OverrideDefaultValue<RowList>(
			new FuncTemplate<Panel?>(() => new VirtualizingStackPanel { CacheLength = RowsNearTheScreen }));
		KeyboardNavigation.TabNavigationProperty.OverrideDefaultValue<RowList>(KeyboardNavigationMode.Local);
	}

	protected override Type StyleKeyOverride => typeof(ItemsControl);

	protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
	{
		base.PrepareContainerForItemOverride(container, item, index);
		KeyboardNavigation.SetTabNavigation(container, KeyboardNavigationMode.Local);
		KeyboardNavigation.SetTabIndex(container, index);
	}

	protected override void ContainerIndexChangedOverride(Control container, int oldIndex, int newIndex)
	{
		base.ContainerIndexChangedOverride(container, oldIndex, newIndex);
		KeyboardNavigation.SetTabIndex(container, newIndex);
	}

	protected override void OnGotFocus(FocusChangedEventArgs e)
	{
		base.OnGotFocus(e);
		KeyboardNavigation.SetTabOnceActiveElement(this, RowOf(e.Source));
	}

	protected override void OnLostFocus(FocusChangedEventArgs e)
	{
		base.OnLostFocus(e);
		KeyboardNavigation.SetTabOnceActiveElement(this, null);
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		var isTab = e.Key == Key.Tab && (e.KeyModifiers & ~KeyModifiers.Shift) == 0;
		if (!e.Handled && isTab && RowOf(e.Source) is { } row)
			e.Handled = MoveFocus(row, (InputElement)e.Source!, e.KeyModifiers);

		base.OnKeyDown(e);
	}

	private bool MoveFocus(Control row, InputElement from, KeyModifiers modifiers)
	{
		var step = modifiers.HasFlag(KeyModifiers.Shift) ? -1 : 1;
		var stops = Stops(row);
		if (stops.ElementAtOrDefault(stops.IndexOf(from) + step) is { } inside)
			return inside.Focus(NavigationMethod.Tab, modifiers);

		for (var index = IndexFromContainer(row) + step; index >= 0 && index < ItemCount; index += step)
		{
			if (Items[index] is EntryRow { Entry.HasSubject: false })
				continue;

			// Avalonia moves the focus only between existing controls, and the next row may have none yet.
			ScrollIntoView(index);
			if (ContainerFromIndex(index) is { } next && Stops(next) is { Count: > 0 } found)
				return (step > 0 ? found[0] : found[^1]).Focus(NavigationMethod.Tab, modifiers);
		}

		return false;
	}

	private Control? RowOf(object? source) =>
		(source as Visual)?.GetSelfAndVisualAncestors().OfType<Control>().FirstOrDefault(c => c.GetVisualParent() == ItemsPanelRoot);

	private static List<InputElement> Stops(Control row) => [.. row.GetVisualDescendants().OfType<InputElement>().Where(IsStop)];

	private static bool IsStop(InputElement e) =>
		e.Focusable && KeyboardNavigation.GetIsTabStop(e) && e.IsEffectivelyVisible && e.IsEffectivelyEnabled;
}
