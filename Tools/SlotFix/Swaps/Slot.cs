using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;

namespace ZZMI_Hub.Tools.SlotFix.Swaps;

internal sealed record SlotSwap(string Slot, IniSection Section, List<IniNode> Tree, bool Hidden, bool Own = false)
{
	public IEnumerable<string> Resources => ResourcesIn(Tree);

	private static IEnumerable<string> ResourcesIn(List<IniNode> nodes) =>
		nodes.OfType<IniEntry>().Select(e => ModAnalysis.ResourceName(e.ValueCode))
			.Concat(nodes.OfType<IniConditional>().SelectMany(c => c.Branches).SelectMany(b => ResourcesIn(b.Body)));
}
