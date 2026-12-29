using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.LodOverrides.Buffers;

internal sealed class BlendOwners(IReadOnlyList<OverrideMatch> overrides)
{
	private readonly ILookup<string, OverrideMatch> _binders = overrides
		.Where(o => o.Ref.Kind is HashKind.Position or HashKind.Blend)
		.SelectMany(o => o.Override.InSlot("vb2").Select(b => (b.ResourceName, Override: o)))
		.ToLookup(x => x.ResourceName, x => x.Override, StringComparer.OrdinalIgnoreCase);

	public OverrideMatch? Of(string resource)
	{
		var owners = _binders[resource].DistinctBy(o => o.Component).ToList();

		return owners is [var owner] ? owner : null;
	}
}
