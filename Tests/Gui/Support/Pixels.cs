using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class Pixels
{
	private const int ColorTolerance = 2;
	private const int BytesPerPixel = 4;

	private readonly byte[] _bytes;
	private readonly int _rowBytes;
	private readonly bool _redFirst;

	private Pixels(WriteableBitmap frame)
	{
		using var buffer = frame.Lock();
		_rowBytes = buffer.RowBytes;
		_redFirst = buffer.Format == PixelFormat.Rgba8888;
		_bytes = new byte[buffer.Size.Height * buffer.RowBytes];
		Marshal.Copy(buffer.Address, _bytes, 0, _bytes.Length);
	}

	public static Pixels Of(TopLevel window) =>
		new(window.CaptureRenderedFrame() ?? throw new InvalidOperationException("Nothing was rendered."));

	public static bool Near(Color a, Color b) =>
		Math.Abs(a.R - b.R) <= ColorTolerance && Math.Abs(a.G - b.G) <= ColorTolerance && Math.Abs(a.B - b.B) <= ColorTolerance;

	public Color At(int x, int y)
	{
		var at = y * _rowBytes + x * BytesPerPixel;
		var (first, green, last) = (_bytes[at], _bytes[at + 1], _bytes[at + 2]);

		return _redFirst ? Color.FromRgb(first, green, last) : Color.FromRgb(last, green, first);
	}

	public IEnumerable<Color> In(Rect box) =>
		from y in Enumerable.Range((int)box.Top, (int)box.Height)
		from x in Enumerable.Range((int)box.Left, (int)box.Width)
		select At(x, y);
}
