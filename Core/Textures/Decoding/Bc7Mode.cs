namespace ZZMI_Hub.Core.Textures.Decoding;

internal sealed record Bc7Mode(
	int Subsets,
	int PartitionBits,
	int ColourBits,
	int AlphaBits,
	Bc7PBits PBits,
	int IndexBits,
	int SecondIndexBits)
{
	public static readonly Bc7Mode[] All =
	[
		new(3, 4, 4, 0, Bc7PBits.PerEndpoint, 3, 0),
		new(2, 6, 6, 0, Bc7PBits.PerPair, 3, 0),
		new(3, 6, 5, 0, Bc7PBits.None, 2, 0),
		new(2, 6, 7, 0, Bc7PBits.PerEndpoint, 2, 0),
		new(1, 0, 5, 6, Bc7PBits.None, 2, 3),
		new(1, 0, 7, 8, Bc7PBits.None, 2, 2),
		new(1, 0, 7, 7, Bc7PBits.PerEndpoint, 4, 0),
		new(2, 6, 5, 5, Bc7PBits.PerEndpoint, 2, 0),
	];

	public int RotationBits { get; } = SecondIndexBits > 0 ? 2 : 0;

	public int IndexSelectionBits { get; } = SecondIndexBits == 3 ? 1 : 0;

	public int Endpoints { get; } = Subsets * 2;

	public int PBitsAt { get; } = EndpointsSize(Subsets, ColourBits, AlphaBits);

	public int IndicesAt { get; } = EndpointsSize(Subsets, ColourBits, AlphaBits) + PBitsSize(Subsets, PBits);

	public int SecondIndicesAt => IndicesAt + 16 * IndexBits - 1;

	private static int EndpointsSize(int subsets, int colourBits, int alphaBits) => subsets * 2 * (3 * colourBits + alphaBits);

	private static int PBitsSize(int subsets, Bc7PBits kind) => kind switch
	{
		Bc7PBits.PerEndpoint => subsets * 2,
		Bc7PBits.PerPair => subsets,
		_ => 0,
	};
}
