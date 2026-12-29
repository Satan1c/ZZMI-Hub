using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Decoding;

internal sealed class RawRows(DdsHeader header, Stream file, SampleGrid grid, bool isBgra) : PixelRows
{
	private const int PixelSize = 4;

	private readonly RowReader _rows = new(file, header.DataOffset, header.Width * PixelSize);

	public override int MostRows => 1;

	public override int Read(int first, Span<Rgba> pixels)
	{
		var row = _rows.Row(first * grid.Step);

		for (var column = 0; column < grid.Width; column++)
		{
			var pixel = row.Slice(column * grid.Step * PixelSize, PixelSize);
			pixels[column] = isBgra
				? new Rgba(pixel[2], pixel[1], pixel[0], pixel[3])
				: new Rgba(pixel[0], pixel[1], pixel[2], pixel[3]);
		}

		return 1;
	}
}
