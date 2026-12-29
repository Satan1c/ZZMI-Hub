using System.Numerics;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.Generator.Lods.Frames;

internal static class Detector
{
	private const int MinVertices = 50;
	private const int MinBorrowVertices = 3;

	private const float ScaleTolerance = 0.05f;
	private const float BorrowScaleTolerance = 0.25f;
	private const float MinOffset = 0.05f;
	private const float MaxResidual = 0.02f;
	private const float MaxBorrowResidual = 0.05f;
	private const float MinimumGain = 2;
	private const float BorrowedShare = 0.9f;

	public static Placement? Detect(IReadOnlyList<Vector3> lod0, IReadOnlyList<Vector3> lod)
	{
		if (lod0.Count < MinVertices || lod.Count < MinVertices || Fit.Of(lod0, lod) is not { } fit)
			return null;

		var fits = FitAll(fit);

		var best = fits.MinBy(f => f.Result.Residual);
		var identity = fits[0];

		if (Math.Abs(best.Result.Scale - 1) > ScaleTolerance || best.Result.Residual >= MaxResidual * fit.Diagonal)
			return null;

		var turned = best.Frame != identity.Frame;
		var rival = turned ? identity.Result.Residual : fit.UnmovedResidual();
		if (best.Result.Residual * MinimumGain > rival)
			return turned ? null : Placement.Unmoved;

		return PlacementOf(best.Frame, best.Result, fit.Diagonal);
	}

	private static List<(sbyte[] Frame, Fit.Result Result)> FitAll(Fit fit)
	{
		var frames = fit.Candidates();
		var results = new Fit.Result[frames.Count];
		Parallel.For(0, frames.Count, i => results[i] = fit.In(frames[i]));

		return [.. frames.Select((frame, i) => (frame, results[i]))];
	}

	public static Placement? Borrow(IReadOnlyList<Vector3> lod0, IReadOnlyList<Vector3> lod, IReadOnlyList<LodRotation> candidates, LodRotation? levelRotation = null)
	{
		if (lod0.Count < MinBorrowVertices || lod.Count < MinBorrowVertices || candidates.Count == 0 || Fit.Of(lod0, lod) is not { } fit)
			return null;

		var identity = fit.BackIn(AxisFrame.Rotations[0], BorrowScaleTolerance);
		var best = candidates.Select(AxisFrame.FrameOf).Select(frame => (Frame: frame, Result: fit.BackIn(frame, BorrowScaleTolerance))).MinBy(f => f.Result.Residual);

		if (Math.Abs(best.Result.Scale - 1) > BorrowScaleTolerance
			|| best.Result.Residual >= MaxBorrowResidual * fit.Diagonal
			|| best.Result.Residual >= BorrowedShare * identity.Residual)
			return InPlace(fit, candidates, identity, lod.Count < MinVertices ? levelRotation : null);

		return PlacementOf(best.Frame, best.Result, fit.Diagonal);
	}

	private static Placement? InPlace(Fit fit, IReadOnlyList<LodRotation> candidates, Fit.Result identity, LodRotation? levelRotation)
	{
		if (fit.Holds(AxisFrame.Rotations[0], MinOffset))
			return null;

		var holding = candidates.Where(rotation => fit.Holds(AxisFrame.FrameOf(rotation), MinOffset)).ToList();
		if (holding.Count != 1)
			return null;

		var frame = AxisFrame.FrameOf(holding[0]);
		var turned = fit.BackIn(frame, BorrowScaleTolerance);

		var agreed = holding[0] == levelRotation;

		return turned.Residual <= identity.Residual && fit.Resembles(frame, turned, checkSize: !agreed) ? new Placement(holding[0], null) : null;
	}

	private static Placement PlacementOf(sbyte[] frame, Fit.Result result, float diagonal)
	{
		var offset = result.Offset.Length() > MinOffset * diagonal ? Rounded(result.Offset) : (LodOffset?)null;
		return new Placement(AxisFrame.ToRotation(frame), offset);
	}

	private static LodOffset Rounded(Vector3 v) => new() { X = Round(v.X), Y = Round(v.Y), Z = Round(v.Z) };

	private static float Round(float value) =>
		// Adding zero turns a negative zero into a positive one.
		MathF.Round(value, 4) + 0f;
}
