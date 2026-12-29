using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;

internal static class WholeIbSections
{
	private static readonly string[] GeometryKeys = ["ib", "handling", "drawindexed", "draw", "drawinstanced", "drawindexedinstanced"];

	public static void Split(LayoutRun run, ComponentSections component)
	{
		var whole = component.Ib.Where(IsWhole).ToList();
		if (whole.Count == 0 || component.Ib.Except(whole).Any(NamesPart))
			return;

		foreach (var section in DeduplicateSkinRuns(run, component, whole))
			SplitSection(run, component, section);
	}

	private static List<IniSection> DeduplicateSkinRuns(
		LayoutRun run, ComponentSections component, List<IniSection> sections)
	{
		if (run.Mod.ResolveSection("CommandListSkinTexture") is not null)
			return sections;

		var unique = new List<IniSection>();
		var hooks = new Dictionary<string, IniSection>(StringComparer.OrdinalIgnoreCase);
		foreach (var section in sections)
		{
			if (!IsDefaultSkinHook(section) || section.Setting("hash") is not { } hash || hooks.TryAdd(hash, section))
			{
				unique.Add(section);
				continue;
			}

			if (section.Setting("match_priority") is { } priority && hooks[hash].Setting("match_priority") is null)
				hooks[hash].Set("match_priority", priority);

			run.Remove(section);
			component.Ib.Remove(section);
			run.Edited(component, section, MessageCode.Dropped, $"duplicate legacy skin hook `[{section.Name}]`");
		}

		return unique;
	}

	private static bool IsDefaultSkinHook(IniSection section) =>
		IniNodes.OnlyHasKeys(section, ["hash", "match_priority", "run"])
		&& section.Body.OfType<IniEntry>().All(e => e.Modifiers.Count == 0)
		&& section.Body.OfType<IniEntry>().Count(e => e.Is("run")) == 1
		&& string.Equals(section.Value("run")?.Trim(), "CommandListSkinTexture", StringComparison.OrdinalIgnoreCase)
		&& section.Setting("match_priority")?.Trim() is null or "0";

	private static bool IsWhole(IniSection section) =>
		!NamesPart(section) && !Candidates.IsCandidate(section) && !GeometryKeys.Any(key => IniNodes.HasKey(section, key))
		&& !section.Walk().Any(e => e.Entry.Key.StartsWith("vb", StringComparison.OrdinalIgnoreCase));

	private static bool NamesPart(IniSection section) =>
		section.IntValue("match_first_index") is not null || PartBranches.Of(section).Refs.Count > 0;

	private static void SplitSection(LayoutRun run, ComponentSections component, IniSection section)
	{
		var source = component.SourceOf(section);
		var parts = source.Parts.OrderBy(p => p.FirstIndex).ToList();
		if (parts.Count < 2 || parts.Select(p => p.FirstIndex).Distinct().Count() != parts.Count)
			return;

		var anchor = section;
		foreach (var part in parts.Skip(1))
			anchor = AddCopy(run, component, section, anchor, part);

		Narrow(run, section, parts[0]);
		run.Edited(component, section, MessageCode.IbSectionSplit, component.Name, parts.Count);
	}

	private static IniSection AddCopy(LayoutRun run, ComponentSections component, IniSection section, IniSection anchor, PartSnapshot part)
	{
		var copy = new IniSection(SectionNames.For(run.Ini, section, part));
		copy.Body.AddRange(section.Body.Where(n => n is not (IniBlank or IniComment)).Select(n => n.Clone()));
		IniNodes.MoveTail(anchor, copy);
		PartRanges.Write(copy, part);

		run.Ini.InsertAfter(anchor, copy);
		component.Ib.Add(copy);

		return copy;
	}

	private static void Narrow(LayoutRun run, IniSection section, PartSnapshot part)
	{
		PartRanges.Write(section, part);
		run.Ini.Rename(section, SectionNames.For(run.Ini, section, part));
	}
}
