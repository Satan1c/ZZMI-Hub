using System.Collections.Frozen;

namespace ZZMI_Hub.Core.Ini;

public static class OverrideKeys
{
	public static readonly IReadOnlyList<string> Names =
	[
		"hash", "format", "width", "height", "width_multiply", "height_multiply", "override_byte_stride", "override_vertex_count",
		"uav_byte_stride", "iteration", "filter_index", "expand_region_copy", "deny_cpu_read", "match_priority", "handling",
		"match_type", "match_usage", "match_bind_flags", "match_cpu_access_flags", "match_misc_flags", "match_byte_width", "match_stride",
		"match_mips", "match_format", "match_width", "match_height", "match_depth", "match_array", "match_msaa", "match_msaa_quality",
		"match_first_vertex", "match_first_index", "match_first_instance", "match_vertex_count", "match_index_count", "match_instance_count",
	];

	private static readonly FrozenSet<string> Settings = Names.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

	public static bool IsSetting(string key) => Settings.Contains(key);
}
