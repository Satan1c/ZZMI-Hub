using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Gui.Desktop.Views.Reports;

public sealed class MarkedText : SelectableTextBlock
{
	public static readonly StyledProperty<string> ValueProperty =
		AvaloniaProperty.Register<MarkedText, string>(nameof(Value), "");

	protected override Type StyleKeyOverride => typeof(SelectableTextBlock);

	public string Value
	{
		get => GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}

	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
	{
		base.OnPropertyChanged(change);
		if (change.Property == ValueProperty)
			Rebuild();
	}

	private void Rebuild()
	{
		Inlines?.Clear();

		var at = Value.IndexOf(Shorten.Mark, StringComparison.Ordinal);
		if (at < 0)
		{
			Inlines?.Add(new Run(Value));
			return;
		}

		var mark = new Run(Shorten.Mark);
		mark.Classes.Add("dim");
		Inlines?.Add(new Run(Value[..at]));
		Inlines?.Add(mark);
		Inlines?.Add(new Run(Value[(at + Shorten.Mark.Length)..]));
	}
}
