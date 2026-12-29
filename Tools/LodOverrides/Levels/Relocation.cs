using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.LodOverrides.Copies;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.LodOverrides.Levels;

internal sealed partial class Relocation(LodSites sites, string step)
{
	[GeneratedRegex(@"LoD(\d+)(?:_\d+)?$", RegexOptions.IgnoreCase)]
	private static partial Regex LevelSuffix();

	private ModContext Main => sites.Main;

	public void Run()
	{
		foreach (var level in sites.Known.GroupBy(k => k.Level))
		{
			if (sites.LevelHome(level.Key) is { } home && home != Main)
				Move(level.Key, level.Select(k => k.Section).ToList(), home);
		}
	}

	private void Move(int level, List<Located> known, ModContext home)
	{
		var overrides = known.Where(l => l.Owner == Main).Select(l => l.Section).ToList();
		var clones = LevelClones([.. overrides, .. known.Where(l => l.Owner != Main).Select(l => l.Section)], level, home);

		foreach (var section in overrides.Concat(clones))
			Transfer(section, home);
	}

	private void Transfer(IniSection section, ModContext home)
	{
		var holder = Main.OwnerOf(section);
		SectionRemoval.Remove(holder.Ini, section);
		FollowFile(section, holder, home);
		home.Ini.Sections.Add(section);
		home.IniEdited(step, ReportSubject.Of(section), MessageCode.LodSectionReceived, Path.GetFileName(holder.IniPath));

		holder.IniEdited(step, ReportSubject.Of(section), MessageCode.LodSectionMoved, Path.GetFileName(home.IniPath));
	}

	private static void FollowFile(IniSection section, ModContext from, ModContext to)
	{
		if (section.Value("filename") is not { } file || from.Directory.Equals(to.Directory, StringComparison.OrdinalIgnoreCase))
			return;

		var relative = Path.GetRelativePath(to.Directory, from.Resolve(file));
		section.Set("filename", relative.Replace(Path.DirectorySeparatorChar, '/'));
	}

	private List<IniSection> LevelClones(List<IniSection> overrides, int level, ModContext home)
	{
		var moving = new List<IniSection>(overrides);

		for (var i = 0; i < moving.Count; i++)
		{
			var found = ReferencedSections(moving[i]).Where(s => Movable(s, level, home, moving));
			moving.AddRange(found.ToList());
		}

		return moving.Skip(overrides.Count).ToList();
	}

	private bool Movable(IniSection section, int level, ModContext home, List<IniSection> moving) =>
		IsClone(section, level) && !home.Ini.Sections.Contains(section) && !InLevelIni(section, level) && !moving.Contains(section) && !UsedOutside(section, moving);

	private bool InLevelIni(IniSection section, int level) =>
		Path.GetFileNameWithoutExtension(Main.OwnerOf(section).IniPath).EndsWith($" LoD{level}", StringComparison.OrdinalIgnoreCase);

	private IEnumerable<IniSection> ReferencedSections(IniSection section) =>
		section.Walk()
			.Select(line => SectionOf(line.Entry))
			.OfType<IniSection>()
			.Distinct();

	private IniSection? SectionOf(IniEntry entry)
	{
		if (entry.Is("run"))
			return Found(entry.ValueCode, IniSectionKind.CommandList);

		return AuthorLodSections.IsVertexBuffer(entry.Key) ? Found(ModAnalysis.ResourceName(entry.ValueCode), IniSectionKind.Resource) : null;
	}

	private IniSection? Found(string name, IniSectionKind kind) =>
		Main.ResolveSection(name)?.Section is { } section && section.Kind == kind ? section : null;

	private bool IsClone(IniSection section, int level) =>
		LevelSuffix().Match(section.Name) is { Success: true } match
		&& match.Groups[1].Value == level.ToString()
		&& Main.ResolveSection(section.Name[..match.Index]) is { } original
		&& original.Section.Kind == section.Kind;

	private bool UsedOutside(IniSection clone, List<IniSection> moving) =>
		sites.Inis.SelectMany(ini => ini.Sections).Any(s => s != clone && !moving.Contains(s) && ReferencedSections(s).Contains(clone));
}
