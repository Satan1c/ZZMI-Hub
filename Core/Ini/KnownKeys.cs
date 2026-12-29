using System.Collections.Frozen;

namespace ZZMI_Hub.Core.Ini;

public static class KnownKeys
{
	private static readonly IReadOnlyList<string> Commands =
	[
		"CheckTextureOverride", "Draw", "DrawIndexed", "DrawIndexedInstanced", "DrawInstanced", "DrawAuto",
		"DrawIndexedInstancedIndirect", "DrawInstancedIndirect", "Dispatch", "DispatchIndirect", "run", "this",
		"preset", "exclude_preset", "handling", "reset_per_frame_limits", "clear", "analyse_options", "dump", "special", "store",
		"if", "elif", "else", "endif", "iniparams", "cursor_mask", "cursor_color", "null",
	];

	private static readonly IReadOnlyList<string> ShaderOverrideKeys =
		["hash", "allow_duplicate_hash", "depth_filter", "model", "disable_scissor", "filter_index"];

	private static readonly IReadOnlyList<string> ShaderRegexKeys = ["shader_model", "temps", "filter_index"];

	private static readonly IReadOnlyList<string> ResourceKeys =
	[
		"max_copies_per_frame", "filename", "type", "format", "color_space", "width", "height", "depth", "mips", "array",
		"msaa", "msaa_quality", "byte_width", "stride", "width_multiply", "height_multiply", "bind_flags", "misc_flags", "data",
	];

	private static readonly IReadOnlyList<string> FilterKeys = ["match_format", "match_dhash", "match_confidence"];

	private static readonly IReadOnlyList<string> KeySectionKeys =
	[
		"key", "back", "type", "delay", "release_delay", "condition", "run", "transition", "release_transition",
		"transition_type", "release_transition_type", "wrap", "smart",
	];

	private static readonly IReadOnlyList<string> PresetKeys = [.. KeySectionKeys, "unique_triggers_required"];

	public static readonly IReadOnlyList<string> ShaderStages = ["vs", "hs", "ds", "gs", "ps", "cs"];

	private static readonly IReadOnlyList<string> CustomShaderKeys =
	[
		.. ShaderStages, "flags", "max_executions_per_frame", "blend", "alpha", "mask", "blend_factor",
		"sample_mask", "alpha_to_coverage", "blend_state_merge", "depth_enable", "depth_write_mask", "depth_func",
		"stencil_enable", "stencil_read_mask", "stencil_write_mask", "stencil_front", "stencil_back", "stencil_ref",
		"depth_stencil_state_merge", "fill", "cull", "front", "depth_clip_enable", "scissor_enable", "multisample_enable",
		"antialiased_line_enable", "depth_bias", "depth_bias_clamp", "slope_scaled_depth_bias", "rasterizer_state_merge",
		"topology", "sampler",
	];

	private static readonly FrozenSet<string> Everywhere =
		new HashSet<string>(
			[
				.. Commands, .. OverrideKeys.Names, .. ShaderOverrideKeys, .. ShaderRegexKeys, .. ResourceKeys,
				.. FilterKeys, .. PresetKeys, .. CustomShaderKeys,
			],
			StringComparer.OrdinalIgnoreCase)
		.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

	public static IReadOnlyList<string> For(IniSectionKind kind) => kind switch
	{
		IniSectionKind.TextureOverride => [.. Commands.Union(OverrideKeys.Names)],
		IniSectionKind.ShaderOverride => [.. Commands, .. ShaderOverrideKeys],
		IniSectionKind.ShaderRegex => ShaderRegexKeys,
		IniSectionKind.CommandList or IniSectionKind.Present => Commands,
		IniSectionKind.CustomShader => [.. Commands, .. CustomShaderKeys],
		IniSectionKind.Resource => ResourceKeys,
		IniSectionKind.Filter => FilterKeys,
		IniSectionKind.Key => KeySectionKeys,
		IniSectionKind.Preset => PresetKeys,
		_ => [],
	};

	public static bool IsKnownAnywhere(string key) =>
		Everywhere.Contains(key) || key.StartsWith("Resource", StringComparison.OrdinalIgnoreCase);
}
