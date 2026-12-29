using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts;

internal sealed class LayoutRun(ModContext mod, string step, IReadOnlySet<IniSection> known, FixerIndex index)
{
	private readonly HashSet<string> _changed = [];

	public ModContext Mod { get; } = mod;

	public string Step => step;

	public FixerIndex Index { get; } = index;

	public IniDocument Ini => Mod.Ini;

	public IReadOnlySet<IniSection> Known { get; } = known;

	public IReadOnlyCollection<string> Changed => _changed;

	public List<BoundBuffers> Bound { get; } = [];

	public void Edited(ComponentSections component, IniSection section, MessageCode code, params object?[] args)
	{
		_changed.Add(component.Name);
		Reported(section, code, args);
	}

	public void Reported(IniSection section, MessageCode code, params object?[] args) =>
		Mod.SectionEdited(section, step, ReportSubject.Of(section), code, args);

	public void Warning(IniSection section, MessageCode code, params object?[] args) =>
		Mod.Report.Warning(step, ReportSubject.Of(section), code, args);

	public void Info(ReportSubject about, MessageCode code, params object?[] args) => Mod.Report.Info(step, about, code, args);

	public void Replace(IniSection old, IniSection replacement) => Ini.Sections[Ini.Sections.IndexOf(old)] = replacement;

	public void Remove(IniSection section) => SectionRemoval.Remove(Ini, section);
}
