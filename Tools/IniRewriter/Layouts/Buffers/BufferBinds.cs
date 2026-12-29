using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;

internal sealed class BufferBinds
{
	private readonly ScopedEntry? _plain;
	private readonly IReadOnlyList<ScopedEntry> _toggled;

	private BufferBinds(ScopedEntry? plain, IReadOnlyList<ScopedEntry> toggled, IReadOnlyList<string> conditions)
	{
		_plain = plain;
		_toggled = toggled;
		Conditions = conditions;
	}

	public bool IsToggled => _toggled.Count > 0;

	public IReadOnlyList<string> Conditions { get; }

	public string? Plain => _plain is null ? null : ValueOf(_plain);

	public string First => ValueOf(_plain ?? _toggled[0]);

	public static BufferBinds? Of(LayoutRun run, IEnumerable<ScopedEntry> lines, IReadOnlyList<BranchScope> scope)
	{
		var reaching = lines.Where(e => !IsPost(e.Entry) && !BranchPaths.Excludes(e.Scope, scope)).ToList();
		if (reaching.Count == 0)
			return null;

		var known = reaching.FindLastIndex(e => BranchPaths.Encloses(e.Scope, scope) && TakesEffect(run, e));
		var plain = known >= 0 ? reaching[known] : reaching.LastOrDefault(e => BranchPaths.Encloses(e.Scope, scope));
		var toggled = reaching.Skip(known + 1).Where(e => !BranchPaths.Encloses(e.Scope, scope)).ToList();

		return new BufferBinds(
			plain,
			[.. toggled.Select(e => e with { Scope = [.. e.Scope.Skip(BranchPaths.Shared(e.Scope, scope))] })],
			[.. ConditionsOf(plain is null ? toggled : [plain, .. toggled], scope)]);
	}

	public static bool IsPost(IniEntry entry) => entry.Modifiers.Contains("post", StringComparer.OrdinalIgnoreCase);

	public List<IniNode> Lines(string key) => Lines(key, withComments: false);

	public List<IniNode> LinesWithComments() => Lines(null, withComments: true);

	private List<IniNode> Lines(string? key, bool withComments)
	{
		var toggled = Nest(_toggled, 0, withComments);

		return _plain is null ? toggled : [new IniEntry(key ?? _plain.Entry.Key, ValueOf(_plain)), .. toggled];
	}

	private static IEnumerable<string> ConditionsOf(IEnumerable<ScopedEntry> lines, IReadOnlyList<BranchScope> scope) =>
		lines.SelectMany(e => e.Scope).Where(s => !scope.Any(around => around.Branch == s.Branch))
			.SelectMany(s => s.Block.Branches).Select(b => b.Condition).OfType<string>().Distinct();

	private static bool TakesEffect(LayoutRun run, ScopedEntry bind)
	{
		var name = ModAnalysis.ResourceName(bind.Entry.ValueCode);

		return !name.StartsWith("Resource", StringComparison.OrdinalIgnoreCase) || run.Mod.NamespaceAnalysis.ResourceNamed(name) is not null;
	}

	private static List<IniNode> Nest(IReadOnlyList<ScopedEntry> binds, int depth, bool withComments)
	{
		var nodes = new List<IniNode>();

		for (var at = 0; at < binds.Count;)
		{
			var block = BlockAt(binds[at], depth);
			var held = block is null ? [binds[at]] : binds.Skip(at).TakeWhile(b => BlockAt(b, depth) == block).ToList();

			if (withComments && depth > 0)
				nodes.AddRange(TakeCommentsAbove(block ?? (IniNode)binds[at].Entry, binds[at].Scope[depth - 1].Branch.Body));

			nodes.Add(block is null ? new IniEntry(binds[at].Entry.Key, ValueOf(binds[at])) : Copy(block, held, depth, withComments));
			at += held.Count;
		}

		return nodes;
	}

	private static List<IniNode> TakeCommentsAbove(IniNode line, List<IniNode> body)
	{
		var end = body.IndexOf(line);
		var start = end;
		while (start > 0 && body[start - 1] is IniComment)
			start--;

		var comments = body[start..end];
		body.RemoveRange(start, comments.Count);

		return comments;
	}

	private static IniConditional? BlockAt(ScopedEntry bind, int depth) => depth < bind.Scope.Count ? bind.Scope[depth].Block : null;

	private static IniConditional Copy(IniConditional block, List<ScopedEntry> held, int depth, bool withComments)
	{
		var last = block.Branches.FindLastIndex(branch => held.Any(b => b.Scope[depth].Branch == branch));
		var copy = new IniConditional();

		foreach (var branch in block.Branches.Take(last + 1))
		{
			var kept = new IniBranch(branch.Kind, branch.Condition);
			kept.Body.AddRange(Nest([.. held.Where(b => b.Scope[depth].Branch == branch)], depth + 1, withComments));
			copy.Branches.Add(kept);
		}

		return copy;
	}

	private static string ValueOf(ScopedEntry bind) => bind.Entry.ValueCode.Trim();
}
