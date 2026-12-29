namespace ZZMI_Hub.Core.Textures.Slots;

internal sealed class LevelCounts
{
	public const int MaxLevel = 255;
	public const double MaxLevelScale = 255.0;

	private readonly int[] _counts = new int[MaxLevel + 1];

	public void Add(byte level) => _counts[level]++;

	public ChannelFeatures Features(int pixels)
	{
		var sum = 0L;
		for (var level = 0; level <= MaxLevel; level++)
			sum += (long)level * _counts[level];

		return new ChannelFeatures(
			Mean: (double)sum / pixels / MaxLevelScale,
			FullShare: _counts[(MaxLevel - TextureFeatures.EndTolerance)..].Sum() / (double)pixels,
			ZeroShare: _counts[..(TextureFeatures.EndTolerance + 1)].Sum() / (double)pixels,
			TopValuesShare: _counts.OrderDescending().Take(TextureFeatures.TopValues).Sum() / (double)pixels);
	}
}
