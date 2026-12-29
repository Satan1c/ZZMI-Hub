using ZZMI_Hub.Core.Buffers.Conversion;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.LodOverrides.Buffers;

internal static class BlendRemapCopy
{
	private const string Weights = "BLENDWEIGHTS0";

	public static byte[] Apply(byte[] data, VertexLayout layout, IReadOnlyDictionary<int, IReadOnlyList<BoneLink>> remap)
	{
		var single = BoneMap.Of(remap.ToDictionary(p => p.Key, p => Largest(p.Value).To));

		if (remap.Values.All(targets => targets.Count == 1) || layout.Find(Weights) is not { } weights)
			return LayoutConverter.Convert(data, layout, layout, single.Remap()).Data;

		var split = new BlendSplit(remap, single, BlendSplit.QuantumOf(weights.Format));

		return LayoutConverter.Convert(data, layout, layout, split).Data;
	}

	public static string? KeyOf(IReadOnlyDictionary<int, IReadOnlyList<BoneLink>>? remap) =>
		remap is null ? null : string.Join(",", remap.OrderBy(p => p.Key)
			.Select(p => $"{p.Key}:{string.Join("+", p.Value.Select(t => $"{t.To}x{t.Share}"))}"));

	private static BoneLink Largest(IReadOnlyList<BoneLink> targets) => targets.MaxBy(t => t.Share)!;
}
