using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Ini.Skips;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.Shared.Planning;

internal static class RetexturedParts
{
	public static bool Contains(ModContext mod, FixerIndex index, OverrideMatch match, ComponentPlan plan, PartSnapshot old, PartSnapshot kept)
	{
		var section = match.Override.Section;
		var lines = LinesOf(mod, section);
		if (lines.Any(ChangesMesh) || lines.Any(ComponentBlend.IsSkip))
			return false;

		return !ComponentOverrides(mod, index, plan)
			.Where(other => other.Info.Section != section)
			.Any(other => Replaces(other.Mod, other.Info, [old.FirstIndex, kept.FirstIndex]));
	}

	public static List<IniNode> CommonLines(IniSection section) =>
		[.. section.Body.Where(node => node is not (IniBlank or IniComment) && !(node is IniEntry entry && NamesDraw(entry))).Select(node => node.Clone())];

	private static bool NamesDraw(IniEntry entry) => EffectlessSections.IsMatchKey(entry) && !entry.Is("match_priority");

	private static IEnumerable<(ModContext Mod, OverrideInfo Info)> ComponentOverrides(ModContext mod, FixerIndex index, ComponentPlan plan)
	{
		string[] owners = [plan.Match.Owner, $"{plan.Match.Character.Name}/{plan.Path.FinalName}"];

		return RelatedMods.Of(mod)
			.SelectMany(related => related.Analysis.Overrides.Select(info => (Mod: related, Info: info)))
			.Where(other => other.Info.Hash is { } hash && index.Find(hash).Any(r => r.Kind != HashKind.Texture && owners.Contains(r.Owner)));
	}

	private static bool Replaces(ModContext mod, OverrideInfo info, int[] firstIndices)
	{
		var lines = LinesOf(mod, info.Section);

		return lines.Any(ChangesMesh)
			|| lines.Any(ComponentBlend.IsSkip) && info.PartRefs.Any(r => firstIndices.Contains(r.FirstIndex));
	}

	private static List<IniEntry> LinesOf(ModContext mod, IniSection section) => [.. mod.NamespaceAnalysis.Expand(section).Select(line => line.Entry)];

	private static bool ChangesMesh(IniEntry entry) => IsDraw(entry) || BindsBuffer(entry) || RunsUnknownList(entry);

	private static bool IsDraw(IniEntry entry) => entry.Key.StartsWith("draw", StringComparison.OrdinalIgnoreCase);

	private static bool BindsBuffer(IniEntry entry) => entry.Is("ib") || entry.Key.StartsWith("vb", StringComparison.OrdinalIgnoreCase);

	private static bool RunsUnknownList(IniEntry entry) => entry.Is("run") && !ZzmiSlotFix.IsProvided(entry.ValueCode.Trim());
}
