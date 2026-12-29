using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;

namespace ZZMI_Hub.Tools.DhashFilter.Calls;

internal sealed record Reach(IReadOnlySet<IniSection> Sections, bool LeadsNowhere)
{
	public static readonly Reach Unknown = new(new HashSet<IniSection>(), LeadsNowhere: true);

	public IReadOnlyList<ScopedEntry> Lines { get; } = [.. Sections.SelectMany(section => section.Walk())];
}
