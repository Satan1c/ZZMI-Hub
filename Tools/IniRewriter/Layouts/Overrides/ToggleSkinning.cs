using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Overrides;

internal static partial class ToggleSkinning
{
	private const string Toggle = @"!?\s*\$\w+(?:\s*==\s*-?\d+)?";

	public static bool TryConvert(IniSection blend, IReadOnlyList<IniSection> texcoords)
	{
		var blocks = blend.Body.OfType<IniConditional>().ToList();
		if (blocks is not [var blendSelector, var skinning] || texcoords is not [var texcoord]
			|| skinning.Branches is not [var draw] || !SkinningPasses.Is(draw)
			|| !IsSelector(blendSelector, "vb2")
			|| blend.Body.Skip(blend.Body.IndexOf(blendSelector) + 1).TakeWhile(n => n != skinning).Any(n => n is IniEntry))
			return false;

		var texcoordBlocks = texcoord.Body.OfType<IniConditional>().ToList();
		if (texcoordBlocks is not [var texcoordSelector] || !IsSelector(texcoordSelector, "vb1")
			|| texcoord.Body.OfType<IniEntry>().Any(e => !e.Is("hash"))
			|| blend.Walk().Any(e => e.Entry.Is("checktextureoverride") || e.Entry.Is("vb1")
				|| (e.Entry.Is("draw") || e.Entry.Is("vb0")) && !e.Scope.Any(s => s.Branch == draw)
				|| e.Entry.Is("vb2") && !e.Scope.Any(s => s.Block == blendSelector))
			|| !blend.Walk().Where("draw").Any())
			return false;

		var pass = new IniBranch(BranchKind.If, VertexOverrides.TexcoordPass);
		pass.Body.AddRange([texcoordSelector.Clone(), blendSelector.Clone(), new IniEntry(KeyNames.CheckTextureOverride, "ib")]);

		var skinningPass = new IniBranch(BranchKind.ElseIf, VertexOverrides.SkinningPass);
		skinningPass.Body.Add(blendSelector);
		skinningPass.Body.AddRange(draw.Body);
		blend.Body.Remove(blendSelector);
		skinning.Branches.Clear();
		skinning.Branches.AddRange([pass, skinningPass]);

		VertexOverrides.EnsureSkip(blend.Body);
		return true;
	}

	private static bool IsSelector(IniConditional selector, string key) => selector.Else is not null
		&& selector.Branches.All(branch =>
			(branch.Kind == BranchKind.Else || branch.Condition is { } condition && ToggleCondition().IsMatch(condition))
			&& SelectsBuffer(branch, key));

	private static bool SelectsBuffer(IniBranch branch, string key) =>
		branch.Body.Where(n => n is not (IniBlank or IniComment)).ToList() switch
		{
			[IniConditional nested] => IsSelector(nested, key),
			[IniEntry entry] => entry.Is(key) && entry.Modifiers.Count == 0,
			_ => false,
		};

	[GeneratedRegex(@"^\s*" + Toggle + @"(?:\s*&&\s*" + Toggle + @")*\s*$")]
	private static partial Regex ToggleCondition();
}
