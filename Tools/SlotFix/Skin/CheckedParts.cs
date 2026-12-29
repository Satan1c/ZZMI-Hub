using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix.Skin;

internal sealed class CheckedParts
{
	private readonly HashSet<IniSection> _checking = [];
	private readonly HashSet<IniSection> _checkingNormalMap = [];

	public void Read(SlotRun run, List<ComponentSections> components)
	{
		_checking.UnionWith(Checking(run, components, SlotTexture.IsRegister));
		_checking.UnionWith(run.Ini.OfKind(IniSectionKind.TextureOverride).Where(section => SetsTextures(run, section)));

		_checkingNormalMap.UnionWith(Checking(run, components, SkinTextures.IsNormalRegister));
	}

	public bool Takes(IniSection part) => _checking.Count == 0 || _checking.Contains(part);

	public bool HidesNormalMap(IniSection part) => _checkingNormalMap.Contains(part);

	private static IEnumerable<IniSection> Checking(SlotRun run, List<ComponentSections> components, Func<string, bool> isWanted)
	{
		var sections = run.Ini.OfKind(IniSectionKind.TextureOverride).Where(section => Checks(run, section, isWanted)).ToHashSet();
		var parts = components.SelectMany(c => PartsCheckedBy(run, c, WholeSections(c).Where(sections.Contains).ToList()));

		return sections.Concat(parts);
	}

	private static IEnumerable<IniSection> PartsCheckedBy(SlotRun run, ComponentSections component, List<IniSection> whole) =>
		component.Ib.Where(part => whole.Exists(section => !IsTooLate(run, section, part)));

	private static bool IsTooLate(SlotRun run, IniSection whole, IniSection part) =>
		string.Equals(whole.Setting("hash"), part.Setting("hash"), StringComparison.OrdinalIgnoreCase)
		&& RunOrder.Of([whole, part]).First() == part
		&& PartDrawSite.Reach(run.Mod, part).Any(e => PartDrawSite.IsDraw(e.Entry));

	private static IEnumerable<IniSection> WholeSections(ComponentSections component) =>
		component.Ib.Where(section => section.Setting("match_first_index") is null).Concat(component.Blend);

	private static bool Checks(SlotRun run, IniSection section, Func<string, bool> isWanted)
	{
		var lines = PartDrawSite.Reach(run.Mod, section).Select(e => e.Entry).ToList();

		return !lines.Any(e => e.Is("this")) && lines.Any(e => ChecksRegister(e, isWanted));
	}

	private static bool ChecksRegister(IniEntry entry, Func<string, bool> isWanted) =>
		TextureLines.IsSkinRun(entry) || (entry.Is("checktextureoverride") && isWanted(entry.ValueCode.Trim()));

	private static bool SetsTextures(SlotRun run, IniSection section) =>
		PartDrawSite.Reach(run.Mod, section).Any(e => TextureFamily.All.Any(f => f.IsRun(e.Entry)));
}
