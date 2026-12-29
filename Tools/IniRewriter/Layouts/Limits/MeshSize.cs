using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Limits;

internal readonly record struct MeshSize(int? Vertices, int? Stride, bool Measured, bool StrideDisagrees = false)
{
	public static MeshSize Of(LayoutRun run, DrawFact draw)
	{
		var position = draw.PositionResource is { } name ? run.Mod.NamespaceAnalysis.ResourceNamed(name) : null;
		var measured = VerticesInFile(position);

		return new MeshSize(measured ?? draw.Vertices, position?.Stride, measured is not null);
	}

	public static MeshSize Of(LayoutRun run, IReadOnlyList<DrawFact> draws, IEnumerable<string> positions)
	{
		var sizes = draws.Concat(Undrawn(draws, positions)).Select(draw => Of(run, draw)).ToList();

		var strides = sizes.Select(s => s.Stride).OfType<int>().Distinct().ToList();

		if (strides.Count > 1)
			return new MeshSize(null, null, false, StrideDisagrees: true);

		var counted = sizes.Any(s => s.Measured) ? sizes.Where(s => s.Measured) : sizes;

		return new MeshSize(counted.Max(s => s.Vertices), strides.Cast<int?>().FirstOrDefault(), sizes.Any(s => s.Measured));
	}

	private static IEnumerable<DrawFact> Undrawn(IReadOnlyList<DrawFact> draws, IEnumerable<string> positions)
	{
		var drawn = draws.Select(draw => draw.PositionResource).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);

		return positions.Where(name => !drawn.Contains(name)).Select(name => new DrawFact(null, name, null));
	}

	private static int? VerticesInFile(ResourceInfo? position)
	{
		if (position is not { Stride: > 0 and var stride, FullPath: { } path } || !File.Exists(path))
			return null;

		var length = new FileInfo(path).Length;

		return length > 0 && length % stride == 0 ? (int)(length / stride) : null;
	}
}
