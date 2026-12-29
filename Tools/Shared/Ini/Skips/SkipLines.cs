using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

public static class SkipLines
{
	public static IEnumerable<IniNode> Only(IEnumerable<IniNode> nodes)
	{
		foreach (var node in nodes)
		{
			if (node is IniEntry entry && (EffectlessSections.IsMatchKey(entry) || ComponentBlend.IsSkip(entry)))
				yield return IniNodes.Fresh(entry);
			else if (node is IniConditional block && Only(block) is { } skipping)
				yield return skipping;
		}
	}

	private static IniConditional? Only(IniConditional block)
	{
		var copy = new IniConditional();
		foreach (var branch in block.Branches)
		{
			var kept = new IniBranch(branch.Kind, branch.Condition);
			kept.Body.AddRange(Only(branch.Body));
			copy.Branches.Add(kept);
		}

		while (copy.Branches.Count > 0 && copy.Branches[^1].Body.Count == 0)
			copy.Branches.RemoveAt(copy.Branches.Count - 1);

		return copy.Branches.Count == 0 ? null : copy;
	}
}
