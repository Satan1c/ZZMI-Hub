namespace ZZMI_Hub.Tests.Data.Textures;

internal sealed class Picture(int width, byte[] rgba)
{
	public int Width { get; } = width;

	public int Height => PixelCount / Width;

	public int PixelCount => rgba.Length / 4;

	public byte Value(int pixel, int channel) => rgba[pixel * 4 + channel];
}
