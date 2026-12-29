using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class PatreonBadge(Window window)
{
	private const double Tolerance = 0.5;
	private const int InsideTheRing = 3;
	private static readonly Color Fill = Color.Parse("#1E1E1E");
	private static readonly Color Ring = Colors.White;

	public HyperlinkButton Link { get; } = window.FindControl<HyperlinkButton>("PatreonLink")!;

	public TextBlock Text => Badge.GetVisualDescendants().OfType<TextBlock>().Single();

	private Control Badge => (Control)Link.Content!;

	public bool HasRing => Pixels.Near(Pixels.Of(window).At((int)Box(Badge).X + 1, (int)Box(Badge).Center.Y), Ring);

	public void IsWhole()
	{
		Assert.True(Badge.IsEffectivelyVisible && Badge.Bounds.Width > 0 && Badge.Bounds.Height > 0);

		foreach (var parent in Badge.GetVisualAncestors())
		{
			var seen = new Rect(Badge.TranslatePoint(default, parent)!.Value, Badge.Bounds.Size);
			var room = new Rect(parent.Bounds.Size).Inflate(Tolerance);

			Assert.True(room.Contains(seen), $"{parent.GetType().Name} {parent.Bounds.Size} clips the badge at {seen}");
		}
	}

	public void IsReadable()
	{
		var pixels = Pixels.Of(window);
		var badge = Box(Badge);

		Assert.True(Pixels.Near(pixels.At((int)badge.X + InsideTheRing, (int)badge.Center.Y), Fill), "The badge has another colour");
		Assert.Contains(pixels.In(Box(Text)), color => Pixels.Near(color, Colors.White));
	}

	private Rect Box(Visual part) => new(part.TranslatePoint(default, window)!.Value, part.Bounds.Size);
}
