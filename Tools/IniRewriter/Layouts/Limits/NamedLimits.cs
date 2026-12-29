using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.IniRewriter.Names.Style;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Limits;

internal static class NamedLimits
{
	private static readonly string[] Siblings = ["Position", "Blend", "Texcoord"];

	public static Dictionary<ComponentSections, IReadOnlyList<IniSection>> Pair(LayoutRun run, IReadOnlyList<ComponentSections> components) =>
		Unknown(run, components)
			.Where(HasOverride)
			.Select(section => (Section: section, Owner: components.FirstOrDefault(c => Owns(c, section))))
			.Where(pair => pair.Owner is not null)
			.GroupBy(pair => pair.Owner!, pair => pair.Section)
			.ToDictionary(group => group.Key, group => (IReadOnlyList<IniSection>)group.ToList());

	public static void WarnAboutUnpaired(LayoutRun run, IReadOnlyList<ComponentSections> components, Dictionary<ComponentSections, IReadOnlyList<IniSection>> paired)
	{
		foreach (var section in Unknown(run, components).Except(paired.Values.SelectMany(s => s)))
			run.Warning(section, MessageCode.VertexCountUnknown);
	}

	private static IEnumerable<IniSection> Unknown(LayoutRun run, IReadOnlyList<ComponentSections> components)
	{
		var lod = components.SelectMany(c => LodLimits.Of(run.Ini, c)).ToHashSet();

		return run.Ini.OfKind(IniSectionKind.TextureOverride)
			.Where(s => !run.Known.Contains(s) && !lod.Contains(s) && IsLimitShaped(s));
	}

	private static bool IsLimitShaped(IniSection section) =>
		section.Setting("hash") is not null
		&& section.Walk().All(l => l.Entry.Is("hash") || l.Entry.Is("override_vertex_count") || l.Entry.Is("override_byte_stride"));

	private static bool HasOverride(IniSection section) =>
		section.Setting("override_vertex_count") is not null
		|| section.Setting("override_byte_stride") is not null;

	private static bool Owns(ComponentSections component, IniSection limit) =>
		component.Position.Concat(component.Blend).Concat(component.Texcoord).Select(Stem).OfType<string>()
			.Any(stem => limit.Name.Length > stem.Length && limit.Name.StartsWith(stem, StringComparison.OrdinalIgnoreCase));

	private static string? Stem(IniSection sibling)
	{
		var kind = Siblings.FirstOrDefault(k => sibling.Name.EndsWith(k, StringComparison.OrdinalIgnoreCase));

		return kind is not null && sibling.Name.Length - kind.Length > KindPrefixes.Override.Length ? sibling.Name[..^kind.Length] : null;
	}
}
