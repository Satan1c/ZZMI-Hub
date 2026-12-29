using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Textures;
using ZZMI_Hub.Tools.SlotFix.Lines;
using ZZMI_Hub.Tools.SlotFix.Overrides;

namespace ZZMI_Hub.Tools.SlotFix.NormalMaps;

internal static class LeftoverMaps
{
	public static void Remove(SlotRun run, List<ComponentSections> components)
	{
		var meshes = SetMeshes(run, components);
		var leftovers = run.Ini.OfKind(IniSectionKind.TextureOverride).Where(s => IsLeftover(run, s, meshes)).ToList();

		var released = new List<string>();
		foreach (var section in leftovers)
		{
			released.Add(ModAnalysis.ResourceName(section.Value("this")!));
			run.Remove(section);
			run.Edited(section, MessageCode.Dropped, $"[{section.Name}]");
		}

		UnusedResources.Drop(run, released);
	}

	private static HashSet<string> SetMeshes(SlotRun run, List<ComponentSections> components) =>
		components.SelectMany(c => c.Ib)
			.Where(part => TextureLines.IsSet(run.Mod, part, SlotTexture.NormalMap))
			.Select(part => part.Setting("hash"))
			.OfType<string>()
			.ToHashSet(StringComparer.OrdinalIgnoreCase);

	private static bool IsLeftover(SlotRun run, IniSection section, HashSet<string> meshes) =>
		meshes.Count > 0 && FinishedTextures.OnlySwaps(section) && run.Swaps.Of(section) is null
		&& section.Value("this") is { } bound && SlotTexture.IsUsable(bound)
		&& DumpTextureName.Parse(run.Mod.ResolveSection(ModAnalysis.ResourceName(bound))?.Section.Value("filename")) is { Slot: SlotTexture.NormalMap } dumped
		&& meshes.Contains(dumped.MeshHash);
}
