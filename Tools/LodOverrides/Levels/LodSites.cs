using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.LodOverrides.Copies;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.LodOverrides.Levels;

internal sealed record Located(ModContext Owner, IniSection Section);

internal sealed class LodSites(ModContext main, string step, FixerIndex index, bool separate)
{
	private readonly List<ModContext> _siblings = SiblingsOf(main);
	private readonly List<IniDocument> _inis = [main.Ini, .. SiblingsOf(main).Select(s => s.Ini)];
	private readonly Inis _levels = new(main, step, SiblingsOf(main).Where(s => SharesNamespace(main, s)).ToList());
	private readonly Dictionary<int, ModContext?> _homes = [];
	private readonly HashSet<(int Level, Located Section)> _known = [];

	public ModContext Main => main;

	public IReadOnlyList<IniDocument> Inis => _inis;

	public IReadOnlyCollection<(int Level, Located Section)> Known =>
		_known.Where(k => k.Section.Owner.Ini.Sections.Contains(k.Section.Section)).ToList();

	public void Note(int level, Located section) => _known.Add((level, section));

	public string UniqueName(string name) => SectionNames.Unique(_inis, name);

	public List<Located> Existing(LodTarget target) => Overrides(target.Matches);

	public List<Located> ExistingParts(LodTarget target) => Overrides(target.MatchesPart);

	private List<Located> Overrides(Func<IniSection, bool> matches) =>
		Contexts().SelectMany(m => m.Ini.OfKind(IniSectionKind.TextureOverride).Where(matches).Select(s => new Located(m, s))).ToList();

	public ModContext? HomeFor(int level, IReadOnlyList<Located> existing) =>
		existing.Count > 0 && SeesMain(existing[0].Owner) && !HomeOfOtherLevel(existing[0].Owner, level) ? existing[0].Owner : LevelHome(level);

	public Located Reconnect(Located copy, IniSection original)
	{
		var (owner, section) = copy;
		if (SeesMain(owner) || section.Value("run") is not { } list || owner.ResolveSection(list) is not null || main.ResolveSection(list) is null)
			return copy;

		SectionRemoval.Remove(owner.Ini, section);
		owner.IniEdited(step, ReportSubject.Of(section), MessageCode.LodSectionMoved, Path.GetFileName(main.IniPath));

		main.Ini.InsertAfter(original, section);
		main.IniEdited(step, ReportSubject.Of(section), MessageCode.LodSectionReceived, Path.GetFileName(owner.IniPath));

		return new Located(main, section);
	}

	public int? LevelOf(Located section) => _known.Where(k => k.Section == section).Select(k => (int?)k.Level).FirstOrDefault();

	private bool SeesMain(ModContext owner) => owner == main || _levels.Created.Contains(owner) || SharesNamespace(main, owner);

	private static bool SharesNamespace(ModContext main, ModContext sibling) =>
		main.Ini.Namespace is { } name && name.Equals(sibling.Ini.Namespace, StringComparison.OrdinalIgnoreCase);

	private bool HomeOfOtherLevel(ModContext owner, int level) => separate && _homes.Any(h => h.Key != level && h.Value == owner);

	public ModContext? LevelHome(int level)
	{
		if (!_homes.TryGetValue(level, out var home))
			_homes[level] = home = Holder(level) ?? (separate ? _levels.Open(level) : main);

		return Track(home);
	}

	private ModContext? Track(ModContext? home)
	{
		if (home is not null && !_inis.Contains(home.Ini))
			_inis.Add(home.Ini);

		return home;
	}

	public void Finish()
	{
		if (separate)
			new Relocation(this, step).Run();

		_levels.Write(index);
		foreach (var sibling in _siblings.Where(s => s.IniChanged))
			SharedHashPriority.Apply(sibling, index, step);
	}

	private IEnumerable<ModContext> Contexts() => [main, .. _siblings, .. _levels.Created];

	private ModContext? Holder(int level)
	{
		var holders = _siblings.Where(s => SeesMain(s) && HoldsOnly(s, level)).ToList();

		return holders.FirstOrDefault(s => _levels.IsFileOf(s, level)) ?? holders.FirstOrDefault();
	}

	private bool HoldsOnly(ModContext sibling, int level)
	{
		var refs = sibling.Ini.OfKind(IniSectionKind.TextureOverride)
			.Select(o => o.Value("hash"))
			.OfType<string>()
			.SelectMany(index.Find)
			.ToList();

		return refs.Any(r => r.Lod == level) && refs.All(r => r.Lod is not null || r.Kind == HashKind.Texture);
	}

	private static List<ModContext> SiblingsOf(ModContext main) =>
		ModGroups.Of(main).Skip(1).Where(m => !m.Skipped && !ModDiscovery.IsDisabled(main.Workspace.Root, m.IniPath)).ToList();
}
