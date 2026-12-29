using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

public static class RelatedMods
{
	public static List<ModContext> Of(ModContext mod) =>
		[.. mod.Workspace.Folders.WithinOrAbove(mod.Directory)];

	public static bool AreRelated(ModContext mod, ModContext other) =>
		other == mod || IsNested(mod.Directory, other.Directory) || IsNested(other.Directory, mod.Directory);

	private static bool IsNested(string folder, string inside) =>
		inside.StartsWith(folder.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
		|| inside.Equals(folder, StringComparison.OrdinalIgnoreCase);
}
