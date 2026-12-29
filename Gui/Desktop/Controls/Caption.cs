using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.TextFormatting;

namespace ZZMI_Hub.Gui.Desktop.Controls;

public sealed class Caption : TextBlock
{
	public static readonly AttachedProperty<bool> UpperProperty =
		AvaloniaProperty.RegisterAttached<Caption, Control, bool>("Upper", inherits: true);

	static Caption() => AffectsMeasure<Caption>(UpperProperty);

	protected override Type StyleKeyOverride => typeof(TextBlock);

	public static bool GetUpper(Control control) => control.GetValue(UpperProperty);

	public static void SetUpper(Control control, bool value) => control.SetValue(UpperProperty, value);

	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
	{
		base.OnPropertyChanged(change);
		if (change.Property == UpperProperty)
			InvalidateTextLayout();
	}

	protected override TextLayout CreateTextLayout(string? text) =>
		base.CreateTextLayout(GetUpper(this) ? text?.ToUpper(CultureInfo.CurrentCulture) : text);
}
