using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace ZZMI_Hub.Gui.Desktop.Controls;

public sealed class SectionTitle : StackPanel
{
	public static readonly StyledProperty<string> NumberProperty = AvaloniaProperty.Register<SectionTitle, string>(nameof(Number), "");
	public static readonly StyledProperty<string> TextProperty = AvaloniaProperty.Register<SectionTitle, string>(nameof(Text), "");

	private readonly TextBlock _number = new() { Classes = { "number" } };
	private readonly Caption _text = new() { Classes = { "title" } };
	private readonly SkewTransform _slant = new();

	public SectionTitle()
	{
		Orientation = Orientation.Horizontal;
		Spacing = 10;
		var tag = new Border { Classes = { "tag" }, Child = _number, RenderTransform = _slant };
		Children.Add(tag);
		Children.Add(_text);
		_slant[!SkewTransform.AngleXProperty] = this.GetResourceObservable("Hub.Slant").ToBinding();
	}

	public string Number
	{
		get => GetValue(NumberProperty);
		set => SetValue(NumberProperty, value);
	}

	public string Text
	{
		get => GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}

	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
	{
		base.OnPropertyChanged(change);
		if (change.Property == NumberProperty)
			_number.Text = Number;
		else if (change.Property == TextProperty)
			_text.Text = Text;
	}
}
