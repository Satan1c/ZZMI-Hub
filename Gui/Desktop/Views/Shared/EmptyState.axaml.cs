using Avalonia;
using Avalonia.Controls;

namespace ZZMI_Hub.Gui.Desktop.Views.Shared;

public sealed partial class EmptyState : UserControl
{
	public static readonly StyledProperty<string> TitleProperty = AvaloniaProperty.Register<EmptyState, string>(nameof(Title), "");
	public static readonly StyledProperty<string> TextProperty = AvaloniaProperty.Register<EmptyState, string>(nameof(Text), "");

	public EmptyState() => InitializeComponent();

	public string Title
	{
		get => GetValue(TitleProperty);
		set => SetValue(TitleProperty, value);
	}

	public string Text
	{
		get => GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}
}
