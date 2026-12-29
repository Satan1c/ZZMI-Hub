using ZZMI_Hub.Core.Textures.Decoding;

namespace ZZMI_Hub.Core.Textures.Dds;

public delegate void PixelRow(ReadOnlySpan<Rgba> row);

public static class Sampler
{
	public const int DefaultSize = 512;

	public static bool Read(DdsHeader header, Stream file, PixelRow take, int maxSize = DefaultSize)
	{
		if (maxSize < 1 || !Limits.Reaches(header, file.Length))
			return false;

		if (SampleGrid.Of(header, maxSize) is not { } grid || PixelRows.Create(header, file, grid) is not { } source)
			return false;

		var pixels = new Rgba[source.MostRows * grid.Width];

		for (var next = 0; next < grid.Height;)
		{
			var count = source.Read(next, pixels);
			for (var row = 0; row < count; row++)
				take(pixels.AsSpan(row * grid.Width, grid.Width));

			next += count;
		}

		return true;
	}
}
