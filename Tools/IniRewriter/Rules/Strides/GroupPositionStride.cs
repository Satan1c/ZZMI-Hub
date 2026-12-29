using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Strides;

internal static class GroupPositionStride
{
	public static int? Of(ModContext mod, OverrideInfo info, FixerIndex? index)
	{
		var strides = mod.NamespaceCache.Feature(cache => new Strides(cache.Overrides, ResourceStrides.Of(cache), index));

		if (index is not null && OwnerOf(info, index, baseOnly: false) is { } owner && strides.ByOwner.TryGetValue(owner, out var stride))
			return stride;

		return strides.Agreed;
	}

	private sealed class Strides
	{
		public Strides(IReadOnlyList<OverrideInfo> group, ResourceStrides resources, FixerIndex? index)
		{
			Agreed = ByteStrideRule.AgreedStride(group, "vb0", resources);

			if (index is null)
				return;

			var owned = group.Select(other => (Owner: OwnerOf(other, index, baseOnly: true), Info: other)).Where(pair => pair.Owner is not null);

			foreach (var component in owned.GroupBy(pair => pair.Owner!, pair => pair.Info))
			{
				if (ByteStrideRule.AgreedStride(component, "vb0", resources) is { } stride)
					ByOwner[component.Key] = stride;
			}
		}

		public int? Agreed { get; }

		public Dictionary<string, int> ByOwner { get; } = [];
	}

	private static string? OwnerOf(OverrideInfo info, FixerIndex index, bool baseOnly)
	{
		if (info.Hash is not { } hash)
			return null;

		var refs = index.Find(hash).Where(r => r.Kind != HashKind.Texture);
		var owners = (baseOnly ? refs.BaseOnly() : refs.ToList()).Select(r => r.Owner).Distinct().ToList();

		return owners is [var owner] ? owner : null;
	}
}
