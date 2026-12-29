using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Duplicates;

public sealed class DuplicateSectionRule : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		var ignored = mod.Ini.Sections
			.DistinctBy(section => section.Name, StringComparer.OrdinalIgnoreCase)
			.Select(section => (Section: section, Winner: mod.ResolveSection(section.Name)))
			.Where(found => found.Winner is not null && found.Winner.Document != mod.Ini);

		foreach (var (section, winner) in ignored)
			Report(mod, step, section, winner!);
	}

	private static void Report(ModContext mod, string step, IniSection section, ResolvedSection winner)
	{
		var impact = Impact.Of(mod, section, winner);
		var about = ReportSubject.Of(section);
		var file = mod.OwnerOf(winner.Section).Name;

		switch (impact.Grade)
		{
			case ImpactGrade.Identical:
				mod.Report.Info(step, about, MessageCode.SectionDefinedTwiceSame, section.Name, file);
				break;
			case ImpactGrade.Texture:
				mod.Report.Warning(step, about, MessageCode.SectionDefinedTwiceTexture, section.Name, file);
				break;
			case ImpactGrade.Mesh:
				mod.Report.Error(step, about, MessageCode.SectionDefinedTwiceMesh, section.Name, file, impact.Reason);
				break;
			case ImpactGrade.MeshList:
				mod.Report.Error(step, about, MessageCode.SectionDefinedTwiceMeshList, section.Name, file, impact.Reason);
				break;
			default:
				mod.Report.Warning(step, about, MessageCode.SectionDefinedTwice, section.Name, file);
				break;
		}
	}
}
