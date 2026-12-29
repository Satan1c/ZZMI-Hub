using System.Collections.Frozen;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Ini.Parsing;

internal static class DuplicateKeys
{
	private static readonly FrozenSet<string> OverrideSettings = new HashSet<string>(
		["hash", "handling", "match_first_index", "match_index_count", "match_vertex_count", "match_priority", "filter_index",
		 "override_vertex_count", "override_byte_stride", "allow_duplicate_hash", "iteration", "depth_filter"],
		StringComparer.OrdinalIgnoreCase)
		.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

	public static void Check(IniDocument document)
	{
		foreach (var section in document.Sections.Where(HasKeysReadOnce))
		{
			var repeated = Entries(section)
				.Where(e => e.Value is not null && IsReadOnce(section, e))
				.GroupBy(e => string.Join(' ', [.. e.Modifiers, e.Key]), StringComparer.OrdinalIgnoreCase)
				.Where(g => g.Count() > 1);

			var laters = repeated.SelectMany(group => group.Skip(1).Select(e => (e, first: group.First())));

			foreach (var (later, first) in laters)
			{
				document.Diagnostics.Add(new IniDiagnostic(DiagnosticSeverity.Warning,
					Message.Of(MessageCode.DuplicateKey, later.Key, first.Line), later.Line, section.Name));
			}
		}
	}

	private static bool HasKeysReadOnce(IniSection section) =>
		section.Kind is IniSectionKind.TextureOverride or IniSectionKind.ShaderOverride
		|| !(section.Kind.IsCommandList() || section.Kind == IniSectionKind.Include);

	private static IEnumerable<IniEntry> Entries(IniSection section) =>
		section.Walk().Where(e => !e.IsConditional || IsAppliedAnywhere(section, e.Entry)).Select(e => e.Entry);

	private static bool IsAppliedAnywhere(IniSection section, IniEntry entry) =>
		section.Kind == IniSectionKind.TextureOverride && OverrideKeys.IsSetting(entry.Key) && !entry.Is("handling");

	private static bool IsReadOnce(IniSection section, IniEntry entry)
	{
		if (section.Kind is IniSectionKind.TextureOverride or IniSectionKind.ShaderOverride)
			return OverrideSettings.Contains(entry.Key);

		// XXMI binds every key and back line of a key section, so repeating them is allowed.
		return !(section.Kind == IniSectionKind.Key && (entry.Is("key") || entry.Is("back")));
	}
}
