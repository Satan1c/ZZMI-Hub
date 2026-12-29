using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini.Renames;

namespace ZZMI_Hub.Tools.LodOverrides.Copies;

internal static partial class LegacyLodNames
{
	private static readonly IniSectionKind[] Kinds = [IniSectionKind.TextureOverride, IniSectionKind.CommandList, IniSectionKind.Resource];

	[GeneratedRegex(@"^(?<base>.*LoD\d+)LoD(?<level>[0-9])(?<number>\d*)$", RegexOptions.IgnoreCase)]
	private static partial Regex DoubledMarker();

	public static void Rename(ModContext mod, string step)
	{
		var taken = new HashSet<string>(mod.NamespaceGroup.SelectMany(m => m.Ini.Sections).Select(s => s.Name), StringComparer.OrdinalIgnoreCase);
		var renames = new Dictionary<ModContext, List<(IniSection Section, string Name)>>();

		foreach (var section in mod.NamespaceGroup.SelectMany(m => m.Ini.Sections.Where(s => Kinds.Contains(s.Kind))).ToList())
		{
			if (CurrentName(mod, section) is not { } name)
				continue;

			var owner = mod.OwnerOf(section);
			if (!taken.Add(name))
			{
				WarnTaken(owner, mod, step, section, name);
				continue;
			}

			renames.TryAdd(owner, []);
			renames[owner].Add((section, name));
		}

		foreach (var (owner, list) in renames)
			SectionRenames.Apply(owner, step, list, [.. mod.NamespaceGroup], MessageCode.LodCopyRenamed);
	}

	private static void WarnTaken(ModContext owner, ModContext mod, string step, IniSection section, string name)
	{
		if (owner.IniPath.Equals(mod.IniPath, StringComparison.OrdinalIgnoreCase))
			owner.Report.Warning(step, ReportSubject.Of(section), MessageCode.LodCopyNameTaken, name);
	}

	private static string? CurrentName(ModContext mod, IniSection section)
	{
		if (DoubledMarker().Match(section.Name) is not { Success: true } match)
			return null;

		if (mod.ResolveSection(match.Groups["base"].Value)?.Section is not { } original)
			return null;

		return SectionNames.LodCopy(original.Name, int.Parse(match.Groups["level"].Value)) + match.Groups["number"].Value;
	}
}
