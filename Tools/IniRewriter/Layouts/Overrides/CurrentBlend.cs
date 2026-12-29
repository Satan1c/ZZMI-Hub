using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Overrides;

internal static partial class CurrentBlend
{
	[GeneratedRegex(@"DRAW_TYPE\s*==\s*1\b", RegexOptions.IgnoreCase)]
	private static partial Regex SkinningRegex();

	public static IEnumerable<BoundBuffers> Read(ComponentSections component, IEnumerable<IniSection> drawing) =>
		drawing.Where(s => !component.Position.Contains(s) && DrawSite.IsCurrent(s))
			.Select(section => Buffers(component, section)).OfType<BoundBuffers>();

	private static BoundBuffers? Buffers(ComponentSections component, IniSection section)
	{
		var entries = section.Walk().ToList();
		var skinning = entries.Where(e => e.Scope.Any(s => IsSkinning(s.Branch))).ToList();

		var position = Value(skinning, "vb0");
		var draw = Value(skinning, "draw");
		var blend = Value(skinning, "vb2") ?? Value(entries, "vb2");
		var texcoord = Value(entries, "vb1") ?? Value(component.Texcoord.SelectMany(s => s.Walk()), "vb1");
		if (position is null || draw is null || blend is null)
			return null;

		return BoundBuffers.Of(component, position, texcoord, blend, draw, converted: false);
	}

	private static bool IsSkinning(IniBranch branch) =>
		branch.Condition is { } condition && SkinningRegex().IsMatch(condition);

	private static string? Value(IEnumerable<ScopedEntry> entries, string key) =>
		entries.Where(key).FirstOrDefault()?.Entry.ValueCode.Trim();
}
