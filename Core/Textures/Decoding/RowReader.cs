namespace ZZMI_Hub.Core.Textures.Decoding;

internal sealed class RowReader(Stream stream, long start, int pitch)
{
	private readonly byte[] _row = new byte[pitch];
	private int _cached = -1;

	public ReadOnlySpan<byte> Row(int index)
	{
		if (index != _cached)
		{
			stream.Position = start + (long)index * pitch;
			stream.ReadExactly(_row);
			_cached = index;
		}

		return _row;
	}
}
