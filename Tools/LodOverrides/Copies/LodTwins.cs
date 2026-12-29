using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.LodOverrides.Levels;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.LodOverrides.Copies;

internal sealed record TwinCopy(Located Copy, IniSection Twin);

internal static class LodTwins
{
	public static List<TwinCopy> CopiesIn(IniDocument ini, IniSection original, List<Located> existing)
	{
		if (existing.Count == 0)
			return [];

		var twins = ini.Sections.Where(s => s != original && IsTwin(s, original)).ToList();

		return existing
			.Select(copy => (Copy: copy, Twin: twins.FirstOrDefault(twin => IsCopy(twin, copy.Section))))
			.Where(x => x.Twin is not null)
			.Select(x => new TwinCopy(x.Copy, x.Twin!))
			.ToList();
	}

	public static List<Located> Others(List<Located> existing, List<TwinCopy> twins) => existing.Except(twins.Select(t => t.Copy)).ToList();

	private static bool IsTwin(IniSection section, IniSection original) =>
		section.Setting("hash") is { } hash
		&& hash.Equals(original.Setting("hash"), StringComparison.OrdinalIgnoreCase)
		&& section.IntSetting("match_first_index") == original.IntSetting("match_first_index");

	private static bool IsCopy(IniSection twin, IniSection candidate) =>
		IsNamedAfter(twin.Name, candidate.Name) && (RunsOnlyListOf(twin, candidate) || HasBranchesOf(twin, candidate));

	private static bool IsNamedAfter(string twin, string candidate) =>
		Regex.IsMatch(candidate, $@"^{Regex.Escape(SectionNames.LodCopyPrefix(twin))}\d+$", RegexOptions.IgnoreCase);

	private static bool RunsOnlyListOf(IniSection twin, IniSection copy)
	{
		var commands = copy.Body
			.Where(n => n is not (IniBlank or IniComment) && !(n is IniEntry entry && OverrideKeys.IsSetting(entry.Key)))
			.ToList();

		if (commands.Count == 0)
			return true;

		return commands is [IniEntry only]
			&& only.Is("run")
			&& twin.Value("run") is { } list
			&& IsNameOrLevelClone(list, only.ValueCode.Trim());
	}

	private static bool HasBranchesOf(IniSection twin, IniSection copy)
	{
		var branches = PartBranches.Branches(copy);
		if (branches.Count == 0)
			return false;

		var emptied = PartBranches.Branches(twin).Zip(branches)
			.Where(pair => AuthorHiddenParts.IsEmptied(pair.Second.Branch))
			.Select(pair => pair.First.Branch)
			.ToHashSet();

		var expected = twin.Walk().Where(line => line.IsConditional && !IsLeftOut(line, emptied)).ToList();
		var commands = copy.Walk().Where(line => line.IsConditional || !OverrideKeys.IsSetting(line.Entry.Key)).ToList();

		return commands.Count == expected.Count
			&& commands.Zip(expected).All(pair => IsCommandOrLevelClone(pair.Second.Entry, pair.First.Entry));
	}

	private static bool IsLeftOut(ScopedEntry line, HashSet<IniBranch> emptied) =>
		!ComponentBlend.IsSkip(line.Entry) && line.Scope.Any(scope => emptied.Contains(scope.Branch));

	private static bool IsCommandOrLevelClone(IniEntry command, IniEntry copy) =>
		copy.Is(command.Key) && IsNameOrLevelClone(command.ValueCode, copy.ValueCode.Trim());

	private static bool IsNameOrLevelClone(string name, string copy) =>
		Regex.IsMatch(copy, $@"^{Regex.Escape(name.Trim())}(?:LoD\d+(?:_\d+)?)?$", RegexOptions.IgnoreCase);
}
