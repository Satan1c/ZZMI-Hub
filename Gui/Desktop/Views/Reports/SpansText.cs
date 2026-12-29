using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Gui.Desktop.Views.Reports;

public sealed class SpansText : TextBlock
{
	public static readonly StyledProperty<IReadOnlyList<TextSpan>> SpansProperty =
		AvaloniaProperty.Register<SpansText, IReadOnlyList<TextSpan>>(nameof(Spans), []);

	public static readonly StyledProperty<bool> WrapProperty =
		AvaloniaProperty.Register<SpansText, bool>(nameof(Wrap));

	protected override Type StyleKeyOverride => typeof(TextBlock);

	public IReadOnlyList<TextSpan> Spans
	{
		get => GetValue(SpansProperty);
		set => SetValue(SpansProperty, value);
	}

	public bool Wrap
	{
		get => GetValue(WrapProperty);
		set => SetValue(WrapProperty, value);
	}

	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
	{
		base.OnPropertyChanged(change);
		if (change.Property == SpansProperty)
			Rebuild();
		else if (change.Property == WrapProperty)
			TextWrapping = Wrap ? Avalonia.Media.TextWrapping.Wrap : Avalonia.Media.TextWrapping.NoWrap;
	}

	private void Rebuild()
	{
		Inlines?.Clear();
		foreach (var span in Spans)
		{
			var run = new Run(span.Text);
			if (span.IsCode)
				run.Classes.Add("inline-code");
			Inlines?.Add(run);
		}
	}
}
