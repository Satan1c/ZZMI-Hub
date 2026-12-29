using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace ZZMI_Hub.Gui.Desktop.Controls;

public sealed class NotchBorder : Decorator
{
	public static readonly StyledProperty<IBrush?> BackgroundProperty = Border.BackgroundProperty.AddOwner<NotchBorder>();
	public static readonly StyledProperty<IBrush?> BorderBrushProperty = Border.BorderBrushProperty.AddOwner<NotchBorder>();
	public static readonly StyledProperty<double> OutlineProperty = AvaloniaProperty.Register<NotchBorder, double>(nameof(Outline));
	public static readonly StyledProperty<double> RadiusProperty = AvaloniaProperty.Register<NotchBorder, double>(nameof(Radius));
	public static readonly StyledProperty<double> NotchProperty = AvaloniaProperty.Register<NotchBorder, double>(nameof(Notch));
	public static readonly StyledProperty<double> ShadowProperty = AvaloniaProperty.Register<NotchBorder, double>(nameof(Shadow));

	static NotchBorder() => AffectsRender<NotchBorder>(BackgroundProperty, BorderBrushProperty, OutlineProperty, RadiusProperty, NotchProperty, ShadowProperty);

	public IBrush? Background
	{
		get => GetValue(BackgroundProperty);
		set => SetValue(BackgroundProperty, value);
	}

	public IBrush? BorderBrush
	{
		get => GetValue(BorderBrushProperty);
		set => SetValue(BorderBrushProperty, value);
	}

	public double Outline
	{
		get => GetValue(OutlineProperty);
		set => SetValue(OutlineProperty, value);
	}

	public double Radius
	{
		get => GetValue(RadiusProperty);
		set => SetValue(RadiusProperty, value);
	}

	public double Notch
	{
		get => GetValue(NotchProperty);
		set => SetValue(NotchProperty, value);
	}

	public double Shadow
	{
		get => GetValue(ShadowProperty);
		set => SetValue(ShadowProperty, value);
	}

	public override void Render(DrawingContext context)
	{
		var inset = Outline / 2;
		var bounds = new Rect(Bounds.Size).Deflate(inset);
		bounds = bounds.WithHeight(Math.Max(0, bounds.Height - Shadow));
		var shape = Shape(bounds, Radius, Notch);

		if (Shadow > 0 && BorderBrush is { } ink)
			using (context.PushTransform(Matrix.CreateTranslation(0, Shadow)))
				context.DrawGeometry(ink, new Pen(ink, Outline), shape);

		context.DrawGeometry(Background, Outline > 0 ? new Pen(BorderBrush, Outline) : null, shape);
	}

	protected override Size MeasureOverride(Size availableSize)
	{
		var extra = new Thickness(Outline, Outline, Outline, Outline + Shadow);
		return base.MeasureOverride(availableSize.Deflate(extra)).Inflate(extra);
	}

	protected override Size ArrangeOverride(Size finalSize)
	{
		var extra = new Thickness(Outline, Outline, Outline, Outline + Shadow);
		Child?.Arrange(new Rect(finalSize).Deflate(Padding).Deflate(extra));
		return finalSize;
	}

	public static Geometry Shape(Rect bounds, double radius, double notch)
	{
		radius = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2);
		notch = Math.Min(notch, Math.Min(bounds.Width, bounds.Height) / 2);
		var corner = new Size(radius, radius);

		var geometry = new StreamGeometry();
		using var figure = geometry.Open();

		figure.BeginFigure(new Point(bounds.Left + radius, bounds.Top), true);
		figure.LineTo(new Point(bounds.Right - notch, bounds.Top));
		figure.LineTo(new Point(bounds.Right, bounds.Top + notch));
		figure.LineTo(new Point(bounds.Right, bounds.Bottom - radius));
		figure.ArcTo(new Point(bounds.Right - radius, bounds.Bottom), corner, 0, false, SweepDirection.Clockwise);
		figure.LineTo(new Point(bounds.Left + radius, bounds.Bottom));
		figure.ArcTo(new Point(bounds.Left, bounds.Bottom - radius), corner, 0, false, SweepDirection.Clockwise);
		figure.LineTo(new Point(bounds.Left, bounds.Top + radius));
		figure.ArcTo(new Point(bounds.Left + radius, bounds.Top), corner, 0, false, SweepDirection.Clockwise);
		figure.EndFigure(true);

		return geometry;
	}
}
