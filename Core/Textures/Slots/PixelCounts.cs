using ZZMI_Hub.Core.Textures.Dds;

namespace ZZMI_Hub.Core.Textures.Slots;

internal sealed class PixelCounts
{
	private static readonly double[] SquaredOffsets = [.. Levels.Select(level => Squared(level / LevelCounts.MaxLevelScale - TextureFeatures.Middle))];
	private static readonly bool[] Neutral = [.. Levels.Select(level => FlatNormal.IsNeutral((byte)level))];

	private readonly LevelCounts _reds = new();
	private readonly LevelCounts _greens = new();
	private int _pixels;
	private int _hardEdges;
	private int _softEdges;
	private int _black;
	private int _neutral;
	private double _spreadSum;
	private byte _highestColour;
	private byte _lowestAlpha = byte.MaxValue;
	private byte _highestAlpha;

	private static IEnumerable<int> Levels => Enumerable.Range(0, LevelCounts.MaxLevel + 1);

	public void Add(ReadOnlySpan<Rgba> row)
	{
		_pixels += row.Length;

		AddLevels(row);
		AddRedEdges(row);
		AddSpread(row);
	}

	private void AddLevels(ReadOnlySpan<Rgba> row)
	{
		foreach (var pixel in row)
		{
			_reds.Add(pixel.Red);
			_greens.Add(pixel.Green);

			var colour = Math.Max(pixel.Red, Math.Max(pixel.Green, pixel.Blue));
			_highestColour = Math.Max(_highestColour, colour);
			_lowestAlpha = Math.Min(_lowestAlpha, pixel.Alpha);
			_highestAlpha = Math.Max(_highestAlpha, pixel.Alpha);

			if (colour <= TextureFeatures.EndTolerance)
				_black++;

			if (Neutral[pixel.Red] && Neutral[pixel.Green])
				_neutral++;
		}
	}

	private void AddRedEdges(ReadOnlySpan<Rgba> row)
	{
		for (var x = 1; x < row.Length; x++)
		{
			var step = Math.Abs(row[x].Red - row[x - 1].Red);
			if (step >= TextureFeatures.HardStep)
				_hardEdges++;
			else if (step > TextureFeatures.EdgeNoise)
				_softEdges++;
		}
	}

	private void AddSpread(ReadOnlySpan<Rgba> row)
	{
		// A floating-point sum depends on its order, so the pixels are added one by one.
		var sum = _spreadSum;
		foreach (var pixel in row)
			sum += Math.Sqrt(SquaredOffsets[pixel.Red] + SquaredOffsets[pixel.Green]);

		_spreadSum = sum;
	}

	public TextureFeatures Features() => new()
	{
		Red = _reds.Features(_pixels),
		Green = _greens.Features(_pixels),
		RedHardEdgeRatio = _hardEdges + _softEdges == 0 ? 0 : _hardEdges / (double)(_hardEdges + _softEdges),
		CentreSpread = _spreadSum / _pixels,
		BlackShare = _black / (double)_pixels,
		NeutralShare = _neutral / (double)_pixels,
		HighestColour = _highestColour,
		LowestAlpha = _lowestAlpha,
		HighestAlpha = _highestAlpha,
	};

	private static double Squared(double value) => value * value;
}
