using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Duplicates;

internal static class SameSection
{
	public static bool Of(ModContext mod, IniSection loser, ResolvedSection winner)
	{
		var resource = loser.Kind == IniSectionKind.Resource;
		if (!Lines(loser.Body, resource).SequenceEqual(Lines(winner.Section.Body, resource)))
			return false;

		return !resource || SameFile(mod, loser, winner);
	}

	public static bool SameBlock(IniConditional first, IniConditional second) =>
		Lines([first], resource: false).SequenceEqual(Lines([second], resource: false));

	private static IEnumerable<string> Lines(IEnumerable<IniNode> nodes, bool resource)
	{
		foreach (var node in nodes)
		{
			if (node is IniEntry entry && !(resource && entry.Is("filename")))
				yield return $"{string.Join(' ', entry.Modifiers)} {entry.Key}={entry.Value?.Trim()}".ToLowerInvariant();

			if (node is IniConditional block)
			{
				foreach (var line in Branches(block, resource))
					yield return line;
			}
		}
	}

	private static IEnumerable<string> Branches(IniConditional block, bool resource)
	{
		foreach (var branch in block.Branches)
		{
			yield return $"{branch.Kind} {branch.Condition?.Trim()}".ToLowerInvariant();

			foreach (var line in Lines(branch.Body, resource))
				yield return line;
		}

		yield return "endif";
	}

	private static bool SameFile(ModContext mod, IniSection loser, ResolvedSection winner)
	{
		var (first, second) = (loser.Value("filename"), winner.Section.Value("filename"));
		if (first is null || second is null)
			return first is null && second is null;

		var left = mod.Files.Resolve(first, mod.Directory);
		var right = mod.Files.Resolve(second, Path.GetDirectoryName(winner.Document.Path) ?? mod.Directory);

		return ModFiles.PathComparer.Equals(left, right) || mod.Files.SameContent(left, right);
	}
}
