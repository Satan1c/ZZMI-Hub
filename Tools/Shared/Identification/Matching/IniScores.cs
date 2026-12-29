using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.Shared.Identification.Matching;

public static class IniScores
{
	public static CharacterScores Own(ModContext mod, FixerIndex index) =>
		mod.Feature(m => CharacterScores.Of(m.Analysis.Overrides
			.Where(o => o.Hash is not null)
			.Select(o => o.Hash!.ToLowerInvariant())
			.Distinct()
			.Select(hash => (IReadOnlyList<HashRef>)index.Find(hash).Where(r => r.Kind != HashKind.Texture).ToList())
			.Where(refs => refs.Count > 0)));

	public static CharacterScores Deciding(ModContext mod, FixerIndex index)
	{
		var own = Own(mod, index);
		return own.HasUnique ? own : CharacterScores.Sum(ModGroups.Of(mod).Select(m => Own(m, index)));
	}
}
