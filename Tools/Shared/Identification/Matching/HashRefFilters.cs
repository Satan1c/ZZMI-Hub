using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.Shared.Identification.Matching;

public static class HashRefFilters
{
	public static List<HashRef> BaseOnly(this IEnumerable<HashRef> refs) => refs.Where(r => r.Lod is null).ToList();
}
