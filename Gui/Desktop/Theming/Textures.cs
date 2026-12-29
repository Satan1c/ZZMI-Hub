using System.Diagnostics;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using ZZMI_Hub.Gui.Themes.Format;

namespace ZZMI_Hub.Gui.Desktop.Theming;

internal sealed class Textures
{
	private readonly Dictionary<string, Bitmap?> _images = [];

	public (IBrush Brush, Size Tile) Create(ThemeTexture? texture, Color under)
	{
		if (texture is null || Source(texture) is not { } source)
			return (new SolidColorBrush(under), default);

		var tile = source.Size;
		var area = new Rect(tile);
		var brush = new DrawingBrush
		{
			Drawing = new DrawingGroup
			{
				Children =
				{
					new GeometryDrawing { Brush = new SolidColorBrush(under), Geometry = new RectangleGeometry(area) },
					new ImageDrawing { ImageSource = source, Rect = area },
				},
			},
			TileMode = TileMode.Tile,
			Stretch = Stretch.None,
			DestinationRect = new RelativeRect(area, RelativeUnit.Absolute),
			SourceRect = new RelativeRect(area, RelativeUnit.Absolute),
		};

		return (brush, tile);
	}

	private IImage? Source(ThemeTexture texture)
	{
		if (Image(texture.Image) is not { } image)
			return null;
		if (texture.Region is not { } region)
			return image;

		var rect = new PixelRect(region.X, region.Y, region.Width, region.Height);
		return new PixelRect(image.PixelSize).Contains(rect) ? new CroppedBitmap(image, rect) : null;
	}

	private Bitmap? Image(string path)
	{
		if (_images.TryGetValue(path, out var image))
			return image;

		try
		{
			image = new Bitmap(path);
		}
		catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
		{
			Trace.TraceWarning($"Texture not read from {path}: {exception.Message}");
			image = null;
		}

		return _images[path] = image;
	}
}
