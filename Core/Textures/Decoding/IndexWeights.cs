namespace ZZMI_Hub.Core.Textures.Decoding;

internal static class IndexWeights
{
	private static readonly int[] Two = [0, 21, 43, 64];
	private static readonly int[] Three = [0, 9, 18, 27, 37, 46, 55, 64];
	private static readonly int[] Four = [0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64];

	public static int[] For(int indexBits) => indexBits switch { 2 => Two, 3 => Three, _ => Four };

	public static int Read(BlockBits bits, int at, int indexBits, int subsets, int partition, int pixel)
	{
		if (pixel == 0)
			return For(indexBits)[bits.Read(at, indexBits - 1)];

		// The top index bit of every anchor pixel is always 0 and is not stored.
		var start = at + pixel * indexBits - Bc7Partitions.AnchorsBefore(subsets, partition, pixel);
		var width = Bc7Partitions.IsAnchor(subsets, partition, pixel) ? indexBits - 1 : indexBits;

		return For(indexBits)[bits.Read(start, width)];
	}

	public static int Mix(int from, int to, int weight) => (from * (64 - weight) + to * weight + 32) >> 6;
}
