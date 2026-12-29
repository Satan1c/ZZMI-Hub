using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Identification.Parts;

public static class IndexCounts
{
	public static int? Of(ModContext mod, string ib)
	{
		var files = mod.Files;
		if (mod.NamespaceAnalysis.ResourceNamed(ModAnalysis.ResourceName(ib)) is not { FullPath: { } path } buffer || !files.Exists(path))
			return null;

		var size = IndexSize(buffer.Format);
		var bytes = size == 0 ? 0 : files.Length(path);

		return size > 0 && bytes > 0 && bytes % size == 0 ? (int)(bytes / size) : null;
	}

	private static int IndexSize(string? format) => format switch
	{
		not null when format.EndsWith("R32_UINT", StringComparison.OrdinalIgnoreCase) => 4,
		not null when format.EndsWith("R16_UINT", StringComparison.OrdinalIgnoreCase) => 2,
		_ => 0,
	};
}
