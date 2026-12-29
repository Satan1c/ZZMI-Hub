using System.Collections.Frozen;

namespace ZZMI_Hub.Core.Ini;

public enum IniSectionKind
{
	Other,
	Include,
	Constants,
	Present,
	Key,
	Preset,
	TextureOverride,
	ShaderOverride,
	ShaderRegex,
	CommandList,
	CustomShader,
	ClearView,
	Pool,
	Resource,
	Filter,
	Settings,
}

public static class IniSectionKinds
{
	private static readonly (string Prefix, IniSectionKind Kind)[] Prefixes =
	[
		("TextureOverride", IniSectionKind.TextureOverride),
		("CommandList", IniSectionKind.CommandList),
		("ShaderOverride", IniSectionKind.ShaderOverride),
		("CustomShader", IniSectionKind.CustomShader),
		("ShaderRegex", IniSectionKind.ShaderRegex),
		("BuiltInCommandList", IniSectionKind.CommandList),
		("BuiltInCustomShader", IniSectionKind.CustomShader),
		("Pool", IniSectionKind.Pool),
		("Resource", IniSectionKind.Resource),
		("Filter", IniSectionKind.Filter),
		("Key", IniSectionKind.Key),
		("Include", IniSectionKind.Include),
		("Preset", IniSectionKind.Preset),
	];

	private static readonly FrozenDictionary<string, IniSectionKind> ExactNames = new Dictionary<string, IniSectionKind>(StringComparer.OrdinalIgnoreCase)
	{
		["Constants"] = IniSectionKind.Constants,
		["Present"] = IniSectionKind.Present,
		["ClearRenderTargetView"] = IniSectionKind.ClearView,
		["ClearDepthStencilView"] = IniSectionKind.ClearView,
		["ClearUnorderedAccessViewUint"] = IniSectionKind.ClearView,
		["ClearUnorderedAccessViewFloat"] = IniSectionKind.ClearView,
		["Hunting"] = IniSectionKind.Settings,
		["Logging"] = IniSectionKind.Settings,
		["System"] = IniSectionKind.Settings,
		["Input"] = IniSectionKind.Settings,
		["Device"] = IniSectionKind.Settings,
		["Rendering"] = IniSectionKind.Settings,
		["Loader"] = IniSectionKind.Settings,
		["Profile"] = IniSectionKind.Settings,
		["Stereo"] = IniSectionKind.Settings,
		["ConvergenceMap"] = IniSectionKind.Settings,
	}.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

	public static string? Prefix(string name) =>
		ExactNames.ContainsKey(name) ? null : Prefixes.Select(p => p.Prefix).FirstOrDefault(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase));

	public static (string Prefix, string Name) Split(string name) =>
		Prefix(name) is { } prefix ? (name[..prefix.Length], name[prefix.Length..]) : ("", name);

	public static IniSectionKind Classify(string name)
	{
		if (ExactNames.TryGetValue(name, out var exact))
			return exact;

		foreach (var (prefix, kind) in Prefixes)
		{
			if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
				return kind;
		}

		return IniSectionKind.Other;
	}

	public static bool IsCommandList(this IniSectionKind kind) => kind is
		IniSectionKind.TextureOverride or IniSectionKind.CommandList or IniSectionKind.Constants or
		IniSectionKind.Present or IniSectionKind.ShaderOverride or IniSectionKind.CustomShader or
		IniSectionKind.ShaderRegex or IniSectionKind.ClearView;

	public static bool IsPrefixed(this IniSectionKind kind) =>
		kind is not (IniSectionKind.Constants or IniSectionKind.Present or IniSectionKind.ClearView or IniSectionKind.Settings or IniSectionKind.Other);
}
