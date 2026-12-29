using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace ZZMI_Hub.Gui.Desktop.Controls;

public sealed class Crawl : Control
{
	public static readonly StyledProperty<IBrush?> BrushProperty = AvaloniaProperty.Register<Crawl, IBrush?>(nameof(Brush));
	public static readonly StyledProperty<double> TileProperty = AvaloniaProperty.Register<Crawl, double>(nameof(Tile));
	public static readonly StyledProperty<double> PeriodProperty = AvaloniaProperty.Register<Crawl, double>(nameof(Period));
	public static readonly StyledProperty<bool> IsCrawlingProperty = AvaloniaProperty.Register<Crawl, bool>(nameof(IsCrawling), true);

	private double _offset;
	private bool _waiting;

	static Crawl() => AffectsRender<Crawl>(BrushProperty, TileProperty);

	public IBrush? Brush
	{
		get => GetValue(BrushProperty);
		set => SetValue(BrushProperty, value);
	}

	public double Tile
	{
		get => GetValue(TileProperty);
		set => SetValue(TileProperty, value);
	}

	public double Period
	{
		get => GetValue(PeriodProperty);
		set => SetValue(PeriodProperty, value);
	}

	public bool IsCrawling
	{
		get => GetValue(IsCrawlingProperty);
		set => SetValue(IsCrawlingProperty, value);
	}

	public double Offset => _offset;

	private bool Moves => IsCrawling && IsVisible && Period > 0 && Tile > 0 && TopLevel.GetTopLevel(this) is not null;

	protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
	{
		base.OnAttachedToVisualTree(e);
		Next();
	}

	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
	{
		base.OnPropertyChanged(change);
		if (change.Property == IsCrawlingProperty || change.Property == PeriodProperty || change.Property == TileProperty || change.Property == IsVisibleProperty)
			Next();
	}

	private void Next()
	{
		if (_waiting || !Moves)
			return;

		_waiting = true;
		TopLevel.GetTopLevel(this)!.RequestAnimationFrame(Frame);
	}

	public void Frame(TimeSpan time)
	{
		_waiting = false;
		if (!Moves)
			return;

		_offset = time.TotalMilliseconds % Period / Period * Tile;
		InvalidateVisual();
		Next();
	}

	public override void Render(DrawingContext context)
	{
		if (Brush is null)
			return;

		using (context.PushClip(new Rect(Bounds.Size)))
		using (context.PushTransform(Matrix.CreateTranslation(_offset, 0)))
			context.FillRectangle(Brush, new Rect(-Tile, 0, Bounds.Width + Tile, Bounds.Height));
	}
}
