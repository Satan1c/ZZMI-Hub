using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Names.Style;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Textures;

namespace ZZMI_Hub.Tools.IniRewriter.Names.Targets;

internal static class DumpTextureNames
{
	public static Dictionary<IniSection, NameWords> Of(ModContext mod, ModFingerprint fingerprint, IReadOnlyDictionary<IniSection, NameWords> named)
	{
		var found = new Dictionary<IniSection, NameWords>();

		var resources = mod.Analysis.Overrides
			.SelectMany(o => o.InSlot("this"))
			.Select(b => b.Resource)
			.OfType<ResourceInfo>()
			.Where(r => !named.ContainsKey(r.Section));

		foreach (var resource in resources)
		{
			if (DumpTextureName.Parse(resource.FileName) is { } dump && Words(fingerprint, dump) is { } words)
				found[resource.Section] = words;
		}

		return found;
	}

	private static NameWords? Words(ModFingerprint fingerprint, DumpTextureName dump)
	{
		var meshes = fingerprint.Overrides
			.Where(o => o.Ref.Kind == HashKind.Ib && string.Equals(o.Override.Hash, dump.MeshHash, StringComparison.OrdinalIgnoreCase))
			.ToList();

		var components = meshes.Select(m => m.Component).Distinct().ToList();
		if (components is not [var component])
			return null;

		var parts = meshes.Select(OverrideNames.Part).Distinct().ToList();

		return OverrideNames.Named(component, parts is [var part] ? part : null, [dump.Slot]);
	}
}
