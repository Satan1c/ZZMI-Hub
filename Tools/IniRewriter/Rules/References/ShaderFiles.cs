using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.References;

internal static class ShaderFiles
{
	private static readonly string[] NotFiles = ["null", "copy"];

	public static void ReportMissing(ModContext mod, string step)
	{
		var stages = mod.Ini.Walk().Where(e => e.Section.Kind is IniSectionKind.CustomShader && KnownKeys.ShaderStages.Contains(e.Entry.Key, StringComparer.OrdinalIgnoreCase));

		foreach (var stage in stages)
		{
			var file = stage.Entry.ValueCode.Trim();
			if (file.Length == 0 || NotFiles.Contains(file, StringComparer.OrdinalIgnoreCase))
				continue;

			if (!mod.Files.Exists(mod.Files.Resolve(file, mod.Directory)))
				mod.Report.Error(step, new ReportSubject(stage.Section.Name, stage.Entry.Line), MessageCode.ShaderFileNotFound, stage.Entry.Key, file);
		}
	}
}
