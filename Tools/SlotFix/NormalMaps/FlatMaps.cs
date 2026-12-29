using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Textures.Slots;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix.NormalMaps;

internal static class FlatMaps
{
	public static void Run(SlotRun run)
	{
		var sections = run.Ini.Sections.Where(s => s.Kind is not (IniSectionKind.Resource or IniSectionKind.Include));

		foreach (var line in sections.SelectMany(s => s.Walk()).Where(IsNormalMap).ToList())
		{
			var resource = ModAnalysis.ResourceName(line.Entry.ValueCode);
			if (run.Samples.OfForSlots(resource) is { } image && FlatNormal.IsFlat(image))
				Flatten(run, line, resource);
		}
	}

	private static bool IsNormalMap(ScopedEntry line) =>
		TextureFamily.All.Any(f => f.SlotOf(line.Entry.Key) == SlotTexture.NormalMap) && !string.IsNullOrWhiteSpace(line.Entry.Value);

	private static void Flatten(SlotRun run, ScopedEntry line, string resource)
	{
		var own = new IniComment(" " + line.Entry);
		line.Entry.Value = "ref " + TextureLines.FlatNormalMap;
		line.Container.Insert(line.Container.IndexOf(line.Entry) + 1, own);

		run.Edited(line.Section, MessageCode.FlatTextureReplaced, Path.GetFileName(run.Files.PathOf(resource)));
	}
}
