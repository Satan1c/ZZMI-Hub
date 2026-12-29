using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Names.Style;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.IniRewriter.Names.Targets;

internal static class CommandListNames
{
	private const string Textures = "Textures";

	public static Dictionary<IniSection, NameWords> Of(IniDocument ini, ModFingerprint fingerprint)
	{
		var named = new Dictionary<IniSection, NameWords>();
		var runs = ini.Walk().Where("run").ToLookup(run => run.Entry.ValueCode.Trim(), run => run.Section, StringComparer.OrdinalIgnoreCase);
		var matches = FirstMatches(fingerprint);

		foreach (var list in ini.OfKind(IniSectionKind.CommandList))
		{
			if (MatchesOf(runs[list.Name].Distinct().ToList(), matches) is { } callers
					&& OwnerOf(callers) is { } owner
					&& (RunSiteRole(callers) ?? Role(list)) is { } role)
				named.TryAdd(list, OverrideNames.Named(owner, null, [role]));
		}

		return named;
	}

	private static Dictionary<IniSection, OverrideMatch> FirstMatches(ModFingerprint fingerprint)
	{
		var first = new Dictionary<IniSection, OverrideMatch>();

		foreach (var match in fingerprint.Overrides)
			first.TryAdd(match.Override.Section, match);

		return first;
	}

	private static List<OverrideMatch>? MatchesOf(List<IniSection> callers, Dictionary<IniSection, OverrideMatch> matches)
	{
		var found = callers.Select(matches.GetValueOrDefault).OfType<OverrideMatch>().ToList();

		return callers.Count > 0 && found.Count == callers.Count ? found : null;
	}

	private static ComponentMatch? OwnerOf(List<OverrideMatch> callers) =>
		callers.Select(c => c.Component).Distinct().ToList() is [var owner] ? owner : null;

	private static string? RunSiteRole(List<OverrideMatch> callers)
	{
		var roles = callers
			.Select(c => c.Ref.Kind is HashKind.Position or HashKind.Blend or HashKind.Texcoord
				? OverrideNames.Role(c).Single()
				: null)
			.Distinct()
			.ToList();

		return roles is [{ } role] ? role : null;
	}

	private static string? Role(IniSection list) =>
		list.Walk()
			.Select(e => BindingRoles.Buffer(e.Entry.Key) ?? (IsTexture(e.Entry.Key) ? Textures : null))
			.FirstOrDefault(r => r is not null);

	private static bool IsTexture(string key) =>
		key.Equals("this", StringComparison.OrdinalIgnoreCase) || BindingRoles.Texture(key) is not null;
}
