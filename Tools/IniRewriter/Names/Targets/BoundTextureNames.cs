using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.IniRewriter.Names.Style;

namespace ZZMI_Hub.Tools.IniRewriter.Names.Targets;

internal static class BoundTextureNames
{
	public static Dictionary<IniSection, NameWords> Of(ModContext mod, IReadOnlyDictionary<IniSection, NameWords> named)
	{
		var bound = new Dictionary<IniSection, NameWords>();

		foreach (var info in mod.Analysis.Overrides.Where(o => !named.ContainsKey(o.Section)))
		{
			var resource = info.InSlot("this").Select(b => b.Resource?.Section).FirstOrDefault(s => s is not null);

			if (resource is not null && WordsOf(resource, named) is { } words)
				bound[info.Section] = words;
		}

		return bound;
	}

	private static NameWords? WordsOf(IniSection resource, IReadOnlyDictionary<IniSection, NameWords> named)
	{
		if (named.TryGetValue(resource, out var words))
			return words;

		var rest = resource.Name[KindPrefixes.Resource.Length..];
		return MessyName.IsMessy(rest) ? null : NameWords.Same(NameBuilder.Words(rest));
	}
}
