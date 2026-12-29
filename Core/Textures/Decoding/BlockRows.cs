using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Decoding;

internal sealed class BlockRows<TBlock>(DdsHeader header, Stream file, SampleGrid grid) : PixelRows
	where TBlock : struct, IBlock<TBlock>
{
	private const int Side = 4;

	private readonly RowReader _rows = new(file, header.DataOffset, TextureLayout.BlocksAcross(header.Width) * TBlock.Size);

	public override int MostRows => (Side - 1) / grid.Step + 1;

	public override int Read(int first, Span<Rgba> pixels)
	{
		var top = first * grid.Step;
		var blocks = _rows.Row(top / Side);
		var count = Math.Min((Side - 1 - top % Side) / grid.Step + 1, grid.Height - first);

		for (var column = 0; column < grid.Width;)
		{
			var left = column * grid.Step;
			var block = TBlock.Read(blocks.Slice(left / Side * TBlock.Size, TBlock.Size));
			var next = Math.Min(column + (Side - 1 - left % Side) / grid.Step + 1, grid.Width);

			for (; column < next; column++)
			{
				for (var row = 0; row < count; row++)
					pixels[row * grid.Width + column] = block.Pixel((top + row * grid.Step) % Side * Side + column * grid.Step % Side);
			}
		}

		return count;
	}
}
