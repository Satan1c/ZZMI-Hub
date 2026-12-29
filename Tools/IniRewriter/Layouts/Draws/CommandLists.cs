using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;

internal static partial class CommandLists
{
	public static List<IniSection> Reached(LayoutRun run, IReadOnlyCollection<IniSection> roots) =>
		roots.SelectMany(run.Mod.NamespaceAnalysis.Expand).Select(e => e.Section).Where(s => !roots.Contains(s)).Distinct().ToList();

	public static bool IsShared(LayoutRun run, IniSection list, ComponentSections component, IReadOnlyCollection<IniSection> owners) =>
		SharedWith(run, list, component, owners).Count > 0;

	public static List<ModContext> SharedWith(LayoutRun run, IniSection list, ComponentSections component, IReadOnlyCollection<IniSection> owners)
	{
		var owned = owners.Concat(Reached(run, owners)).ToHashSet();

		return run.Mod.NamespaceGroup
			.Where(mod => mod.Ini.Sections.Any(s =>
				!owned.Contains(s) && !IsLodOverride(run, s, component, owners) && !IsPeerOfComponent(run, mod, s, component)
				&& run.Mod.NamespaceAnalysis.Expand(s).Any(e => e.Section == list)))
			.ToList();
	}

	private static bool IsPeerOfComponent(LayoutRun run, ModContext holder, IniSection section, ComponentSections component) =>
		holder != run.Mod && section.Setting("hash") is { } hash && run.Index.Find(hash).Any(r => r.Owner == component.Name);

	public static bool IsLodOverride(LayoutRun run, IniSection section, ComponentSections component, IReadOnlyCollection<IniSection> owners)
	{
		if (section.Setting("hash") is not { } hash)
			return false;

		var refs = run.Index.Find(hash);
		if (refs.Count == 0)
			return owners.Any(owner => IsLodOverrideOf(section, owner));

		return refs.Any(r => r.Lod is not null && r.Owner == component.Name
			&& (r.Kind == HashKind.Blend && component.Blend.Any(owners.Contains)
				|| r.Kind == HashKind.Position && component.Position.Any(owners.Contains)));
	}

	private static bool IsLodOverrideOf(IniSection section, IniSection owner) =>
		(section.Name.Length > owner.Name.Length
			&& section.Name.StartsWith(owner.Name, StringComparison.OrdinalIgnoreCase)
			&& LodSuffix().IsMatch(section.Name[owner.Name.Length..]))
		|| LodInfix().Matches(section.Name).Any(level =>
			section.Name.Remove(level.Index, level.Length).Equals(owner.Name, StringComparison.OrdinalIgnoreCase));

	[GeneratedRegex(@"^[._ -]?LoD\d+$", RegexOptions.IgnoreCase)]
	private static partial Regex LodSuffix();

	[GeneratedRegex(@"LoD\d*(?=[a-z])", RegexOptions.IgnoreCase)]
	private static partial Regex LodInfix();
}
