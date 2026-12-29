using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Core.Mods.Pipeline;

internal sealed record ModTies(string? Namespace, IReadOnlySet<string> Files)
{
	public static ModTies Of(ModContext mod, IEnumerable<string> changed)
	{
		var onDisk = mod.AsOnDisk();

		return new ModTies(onDisk.Namespace, new HashSet<string>([.. ModReferences.Of(onDisk).Files, .. changed], ModFiles.PathComparer));
	}

	public bool Share(ModTies other) =>
		Files.Overlaps(other.Files) || Namespace is not null && Namespace.Equals(other.Namespace, StringComparison.OrdinalIgnoreCase);
}
