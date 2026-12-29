using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.Shared.Identification.Matching;

public static class UnknownMeshHashes
{
	public static List<string> Of(ModContext mod, FixerIndex index) =>
		mod.NamespaceAnalysis.Overrides
			.Where(o => o.Hash is not null && !BindsTexture(o) && !index.Find(o.Hash).Any(r => r.Kind != HashKind.Texture))
			.Select(o => o.Hash!.ToLowerInvariant())
			.Distinct()
			.ToList();

	public static void ReportOnce(ModContext mod, FixerIndex index)
	{
		if (mod.Report.Entries.Any(e => e.Code == MessageCode.MeshHashesUnknown))
			return;

		var unknown = Of(mod, index);
		if (unknown.Count > 0)
			mod.Report.Info("identify", null, MessageCode.MeshHashesUnknown, string.Join(", ", unknown));
	}

	private static bool BindsTexture(OverrideInfo info) =>
		info.Bindings.Any(b => b.IsSlot("this") || b.Slot.StartsWith("ps-t", StringComparison.OrdinalIgnoreCase));
}
