using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;

internal readonly record struct PartCandidate(IniSection Section, PartSnapshot Part);

internal static class Candidates
{
	public static List<PartCandidate> Of(ComponentSections component, IEnumerable<IniSection> sections) =>
		sections
			.Where(s => s.IntValue("match_first_index") is { })
			.Where(IsCandidate)
			.Select(s => (Section: s, Part: PartLookup.Find(component.SourceOf(s), s)))
			.Where(x => x.Part is not null)
			.Select(x => new PartCandidate(x.Section, x.Part!))
			.ToList();

	public static bool IsCandidate(IniSection section)
	{
		if (section.Body.OfType<IniConditional>().Any())
			return false;

		return section.Body.All(n => n is IniBlank or IniComment || n is IniEntry e && IsCandidateLine(e));
	}

	public static bool Skips(IniSection section) => section.Body.OfType<IniEntry>().Any(ComponentBlend.IsSkip);

	public static List<IniEntry> CommandLines(IniSection section) =>
		section.Body.OfType<IniEntry>()
			.Where(e => !e.Is("hash") && !e.Key.StartsWith("match_", StringComparison.OrdinalIgnoreCase))
			.ToList();

	public static string Placement(IniSection section)
	{
		var lines = section.Body.OfType<IniEntry>()
			.Where(IsPlacement)
			.Select(e => $"{e.Key.ToLowerInvariant()}={e.ValueCode.Trim().ToLowerInvariant()}")
			.Order(StringComparer.Ordinal);

		return string.Join(";", lines);
	}

	public static void RemoveOthers(LayoutRun run, List<PartCandidate> ordered)
	{
		foreach (var other in ordered.Skip(1))
			run.Remove(other.Section);
	}

	private static bool IsCandidateLine(IniEntry entry)
	{
		if (entry.Is("hash"))
			return true;
		if (entry.Is("handling"))
			return string.Equals(entry.ValueCode.Trim(), "skip", StringComparison.OrdinalIgnoreCase);
		if (entry.Is("run"))
			return entry.ValueCode.Trim().EndsWith("SetTextures", StringComparison.OrdinalIgnoreCase);
		if (entry.Key.StartsWith("match_", StringComparison.OrdinalIgnoreCase))
			return true;

		return entry.Key.StartsWith("Resource\\", StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsPlacement(IniEntry entry) =>
		entry.Is("handling") || entry.Is("run") || entry.Is("match_priority")
		|| entry.Key.StartsWith("Resource\\", StringComparison.OrdinalIgnoreCase);
}
