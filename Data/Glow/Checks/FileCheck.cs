using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.Glow.Layouts;

namespace ZZMI_Hub.Data.Glow.Checks;

public static class FileCheck
{
	public static List<Finding> Run(IniDocument ini, AssetComponents assets)
	{
		var layouts = Parser.Parse(ini, assets);
		var branches = ini.Find(Parser.SectionName) is { } section ? BranchChecks.Of(section.Body) : [];

		return [.. Names(layouts).Concat(branches).OrderBy(finding => finding.Line)];
	}

	private static IEnumerable<Finding> Names(GlowLayouts layouts) =>
		layouts.Unresolved
			.Select(name => new Finding(name.Line, Message.Of(MessageCode.GlowNameUnresolved, name.Name)))
			.Concat(layouts.AmbiguousLines.Select(ambiguous => new Finding(
				ambiguous.Value.Min(), Message.Of(MessageCode.GlowTargetAmbiguous, Spell(ambiguous.Key), string.Join(", ", ambiguous.Value)))));

	private static string Spell(GlowTarget target) => $"{target.Character} {target.Component}{target.Part}";
}
