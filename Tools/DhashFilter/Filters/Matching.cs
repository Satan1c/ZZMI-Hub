using System.Globalization;
using System.Numerics;

namespace ZZMI_Hub.Tools.DhashFilter.Filters;

internal static class Matching
{
	public const float Confidence = 0.90f;
	private const float DhashBits = 64;
	private const int MaxDistance = (int)((1 - Confidence) * DhashBits);

	public static readonly string ConfidenceText = Confidence.ToString("0.00", CultureInfo.InvariantCulture);

	public static bool Matches(ulong first, ulong second) => BitOperations.PopCount(first ^ second) <= MaxDistance;
}
