using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.IniRewriter.Skips;

internal static class SharedBuffers
{
	public static bool MeanTheSame(FixerIndex index, string ib, string blend, int? first = null, int? count = null)
	{
		var sameIb = Live(index, ib, HashKind.Ib);
		var others = Live(index, blend, HashKind.Blend).Where(r => !Same(r.Component.Ib, ib));

		return sameIb.All(r => Same(r.Component.Blend, blend)) && !others.Any(r => HasRange(r, first, count));
	}

	private static IEnumerable<HashRef> Live(FixerIndex index, string hash, HashKind kind) =>
		index.Find(hash).Where(r => r.Kind == kind && (r.Lod is not null || r.Version == r.Character.Latest()));

	private static bool HasRange(HashRef other, int? first, int? count) =>
		first is null || other.Component.Parts.Any(p =>
			p.FirstIndex == first && (count is null || p.IndexCount is null || p.IndexCount == count));

	private static bool Same(string? hash, string other) => other.Trim().Equals(hash?.Trim(), StringComparison.OrdinalIgnoreCase);
}
