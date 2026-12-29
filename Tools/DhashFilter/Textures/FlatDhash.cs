namespace ZZMI_Hub.Tools.DhashFilter.Textures;

internal static class FlatDhash
{
	private const int Channels = 4;
	private const int ChannelBits = 16;

	public static bool Is(ulong dhash) =>
		// XXMI gives a flat texture a dhash made only of its colour: up to 16 ones in a row per channel.
		Enumerable.Range(0, Channels).All(channel => IsLevel((ushort)(dhash >> (channel * ChannelBits))));

	private static bool IsLevel(ushort bits) => FillsFromLowest(bits) || FillsFromLowest((ushort)~bits);

	private static bool FillsFromLowest(ushort bits) => (bits & (bits + 1)) == 0;
}
