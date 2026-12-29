using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.SlotFix.Textures;

internal sealed partial record NamedPair(ModContext Mod, IniSection Light, IniSection Material, string Scheme)
{
	[GeneratedRegex(@"^(?<head>.*)(?<role>LightMap|MaterialMap)(?<tail>.*)$", RegexOptions.IgnoreCase)]
	private static partial Regex RoleRegex();

	public static List<NamedPair> In(ModContext mod) =>
	[
		.. mod.Analysis.Resources.Values
			.Where(r => !r.Name.Contains('\\') && RoleRegex().IsMatch(r.Name))
			.GroupBy(r => Stem(r.Name), StringComparer.OrdinalIgnoreCase)
			.Select(group => Of(mod, [.. group]))
			.OfType<NamedPair>(),
	];

	private static NamedPair? Of(ModContext mod, List<ResourceInfo> group)
	{
		var lights = group.Where(r => IsLight(r.Name)).ToList();
		var materials = group.Where(r => !IsLight(r.Name)).ToList();
		if (lights.Count != 1 || materials.Count != 1)
			return null;

		var scheme = $"{Tail(lights[0].Name)}|{FileTail(lights[0])}|{FileTail(materials[0])}";

		return new NamedPair(mod, lights[0].Section, materials[0].Section, scheme);
	}

	private static bool IsLight(string name) =>
		RoleRegex().Match(name).Groups["role"].Value.Equals("LightMap", StringComparison.OrdinalIgnoreCase);

	private static string Stem(string name)
	{
		var match = RoleRegex().Match(name);

		return match.Groups["head"].Value + "|" + match.Groups["tail"].Value;
	}

	private static string Tail(string text) =>
		RoleRegex().Match(text) is { Success: true } match ? match.Groups["tail"].Value.ToLowerInvariant() : "-";

	private static string FileTail(ResourceInfo resource) =>
		resource.FullPath is { } path ? Tail(Path.GetFileName(path)) : "-";
}
