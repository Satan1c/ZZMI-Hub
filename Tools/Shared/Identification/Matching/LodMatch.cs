using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.Shared.Identification.Matching;

public sealed record LodMatch(ComponentMatch Component, int Level)
{
	public static List<LodMatch> Of(IEnumerable<(OverrideInfo Override, List<HashRef> Refs)> overrides)
	{
		var lods = overrides.Where(x => x.Refs.Count > 0 && x.Refs.All(r => r.Lod is not null)).ToList();
		var votes = ModFingerprint.OwnerVotes(lods);

		return lods
			.SelectMany(x => ModFingerprint.OwnedBy(x.Refs, votes))
			.Select(r => new LodMatch(new ComponentMatch(r.Character, r.Component.Name, r.Version.Index), r.Lod!.Value))
			.Distinct()
			.ToList();
	}
}
