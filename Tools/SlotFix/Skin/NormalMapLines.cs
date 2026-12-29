using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix.Skin;

internal sealed class NormalMapLines(ModContext mod, IniSection part)
{
	private readonly List<ScopedEntry> _lines = [.. Walk(mod, part)];

	public bool MayReach(List<IniNode> body, IReadOnlyList<BranchScope> scope) =>
		BranchScopes.Always(body, Binds) || Until(body).Any(e => Binds(e.Entry) && !BranchScopes.AreExclusive(e.Scope, scope) && !GivesWay(e, scope));

	private IEnumerable<ScopedEntry> Until(List<IniNode> body) => _lines.Take(_lines.FindLastIndex(e => e.Container == body) + 1);

	private bool GivesWay(ScopedEntry line, IReadOnlyList<BranchScope> scope) =>
		IsSlotLine(line.Entry) && IsDeeper(line, scope) && !_lines.Exists(e => IsRun(e.Entry) && IsDeeper(e, scope) && BranchScopes.Covers(e.Scope, line.Scope));

	private static bool IsDeeper(ScopedEntry line, IReadOnlyList<BranchScope> scope) =>
		line.Scope.Count > scope.Count && BranchScopes.Covers(scope, line.Scope);

	private static bool IsRun(IniEntry entry) => TextureFamily.All.Any(f => f.IsRun(entry));

	public static bool IsInBlock(IniNode node) =>
		node is IniConditional block && block.Branches.Exists(b => b.Body.Exists(n => n is IniEntry e && IsOwn(e) || IsInBlock(n)));

	private static bool IsOwn(IniEntry entry) =>
		IsSlotLine(entry) && !ModAnalysis.ResourceName(entry.ValueCode).Equals(TextureLines.FlatNormalMap, StringComparison.OrdinalIgnoreCase);

	public static bool Binds(IniEntry entry) => IsSlotLine(entry) || SkinTextures.IsNormalRegister(entry.Key);

	private static bool IsSlotLine(IniEntry entry) => TextureLines.IsSlotLine(entry, SlotTexture.NormalMap);

	private static IEnumerable<ScopedEntry> Walk(ModContext mod, IniSection part)
	{
		var open = new HashSet<IniSection> { part };

		return DepthFirst.Walk(Steps(mod, part, [], open), step => step.List is { } list ? Steps(mod, list, step.Line.Scope, open) : [])
			.Where(step => step.List is null)
			.Select(step => step.Line);
	}

	private static IEnumerable<(ScopedEntry Line, IniSection? List)> Steps(
		ModContext mod, IniSection section, IReadOnlyList<BranchScope> outer, HashSet<IniSection> open)
	{
		foreach (var entry in section.Walk())
		{
			var scoped = entry with { Scope = [.. outer, .. entry.Scope] };

			if (PartDrawSite.ListOf(mod, entry.Entry) is { } list && open.Add(list))
			{
				yield return (scoped, list);
				open.Remove(list);
			}

			yield return (scoped, null);
		}
	}
}
