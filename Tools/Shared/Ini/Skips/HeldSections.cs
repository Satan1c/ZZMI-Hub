using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Tools.Shared.Ini.Renames;

namespace ZZMI_Hub.Tools.Shared.Ini.Skips;

public sealed class HeldSections(ModContext mod)
{
	private NameReferences? _references;

	private NameReferences References => _references ??= new NameReferences(RelatedMods.Of(mod), new HashSet<IniSection>());

	public bool Holds(IniSection section) => SkipOnlySections.HasNote(section) || IsNamed(section);

	public bool IsNamed(IniSection section) => References.Live(section);
}
