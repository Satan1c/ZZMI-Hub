namespace ZZMI_Hub.Core.Textures.Slots;

public static partial class Rules
{
	private static readonly PairTerm[] PairTerms =
	[
		new(f => f.RedHardEdgeRatio, 5.7),
		new(f => f.Red.BinaryShare, -3.2),
		new(f => f.Green.ZeroShare, 2.6),
		new(f => f.Green.Mean, -6.3),
		new(f => f.Red.FullShare, -2.7),
		new(f => f.Red.TopValuesShare, 12.7),
	];

	public const double PairMargin = 4;

	public static PairOrder OrderPair(TextureFeatures first, TextureFeatures second)
	{
		var score = PairScore(first, second);

		if (Math.Abs(score) < PairMargin)
			return PairOrder.Abstain;

		return score > 0 ? PairOrder.FirstIsLightMap : PairOrder.SecondIsLightMap;
	}

	public static double PairScore(TextureFeatures first, TextureFeatures second) =>
		PairTerms.Sum(term => term.Weight * (term.Measure(first) - term.Measure(second)));

	private readonly record struct PairTerm(Func<TextureFeatures, double> Measure, double Weight);
}
