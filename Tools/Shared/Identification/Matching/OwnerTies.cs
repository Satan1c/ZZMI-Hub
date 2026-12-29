using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.Shared.Identification.Matching;

public static class OwnerTies
{
	public static Dictionary<IniSection, List<HashRef>> Of(ModContext mod, FixerIndex index)
	{
		var scores = IniScores.Deciding(mod, index);
		var tied = mod.Analysis.Overrides
			.Where(o => o.Hash is not null)
			.Select(o => (Override: o, Refs: Current(scores.Tied(index.Find(o.Hash!).Where(r => r.Kind != HashKind.Texture).ToList()))))
			.Where(x => x.Refs.Count > 0)
			.ToList();

		var votes = ModFingerprint.OwnerVotes(tied);

		return tied.ToDictionary(x => x.Override.Section, x => Best(x.Refs, votes));
	}

	private static List<HashRef> Current(List<HashRef> refs)
	{
		var current = refs.Where(r => r.Version.Index == r.Character.Latest().Index).ToList();

		return current.Count > 0 ? current : refs;
	}

	private static List<HashRef> Best(List<HashRef> refs, Dictionary<string, int> votes)
	{
		var most = refs.Max(r => votes[r.Owner]);

		return
		[
			.. refs
				.Where(r => votes[r.Owner] == most)
				.GroupBy(r => r.Owner)
				.Select(owner => owner.MaxBy(r => r.Version.Index)!),
		];
	}
}
