using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Queries;

public static class IniQueryExtensions
{
	public static IEnumerable<ScopedEntry> Walk(this IniSection section) => Walk(section, section.Body, []);

	public static IEnumerable<ScopedEntry> Walk(this IniDocument document) => document.Sections.SelectMany(Walk);

	public static IEnumerable<IniBranch> Branches(this IniSection section) => Branches(section.Body);

	public static IEnumerable<IniComment> Comments(this IniSection section) =>
		section.Branches().SelectMany(b => b.Body).Concat(section.Body).OfType<IniComment>();

	public static IEnumerable<ScopedEntry> Where(this IEnumerable<ScopedEntry> entries, string key) =>
		entries.Where(e => e.Entry.Is(key));

	public static string? Value(this IniSection section, string key) =>
		section.Body.OfType<IniEntry>().FirstOrDefault(e => e.Is(key))?.ValueCode;

	public static int? IntValue(this IniSection section, string key) =>
		int.TryParse(section.Value(key), out var value) ? value : null;

	public static string? Setting(this IniSection section, string key) => section.Walk().Where(key).FirstOrDefault()?.Entry.ValueCode;

	public static int? IntSetting(this IniSection section, string key) =>
		int.TryParse(section.Setting(key), out var value) ? value : null;

	public static void SetSetting(this IniSection section, string key, string value, string? after = null)
	{
		if (section.Walk().Where(key).FirstOrDefault() is { } existing)
			existing.Entry.Value = value;
		else
			section.Set(key, value, after);
	}

	public static void Set(this IniSection section, string key, string value, string? after = null)
	{
		var existing = section.Body.OfType<IniEntry>().FirstOrDefault(e => e.Is(key));
		if (existing is not null)
		{
			existing.Value = value;
			return;
		}

		var anchor = after is null ? -1 : section.Body.FindIndex(n => n is IniEntry e && e.Is(after));
		var insertAt = anchor >= 0 ? anchor + 1 : section.Body.FindIndex(n => n is IniConditional);
		if (insertAt < 0)
			insertAt = section.Body.FindLastIndex(n => n is not IniBlank) + 1;

		section.Body.Insert(insertAt, new IniEntry(key, value));
	}

	public static void PruneEmptyBlocks(this IniSection section) => PruneEmptyBlocks(section.Body);

	public static void RemoveWithEmptyBlocks(this ScopedEntry line)
	{
		line.Container.Remove(line.Entry);

		for (var depth = line.Scope.Count - 1; depth >= 0; depth--)
		{
			var block = line.Scope[depth].Block;
			if (block.Branches.Any(b => HasEntries(b.Body)))
				return;

			var holder = depth == 0 ? line.Section.Body : line.Scope[depth - 1].Branch.Body;
			holder.RemoveAll(n => ReferenceEquals(n, block));
		}
	}

	private static IEnumerable<ScopedEntry> Walk(IniSection section, List<IniNode> nodes, IReadOnlyList<BranchScope> scope)
	{
		var open = new Stack<WalkFrame>();
		open.Push(new WalkFrame(nodes, scope));

		while (open.TryPeek(out var frame))
		{
			if (frame.NextBranch() is { } branch)
			{
				open.Push(new WalkFrame(branch.Body, [.. frame.Scope, new BranchScope(frame.Block!, branch)]));
				continue;
			}

			if (!frame.NextNode(out var node))
			{
				open.Pop();
				continue;
			}

			if (node is IniEntry entry)
				yield return new ScopedEntry(section, entry, frame.Scope, frame.Nodes);
			else if (node is IniConditional block)
				frame.Enter(block);
		}
	}

	private sealed class WalkFrame(List<IniNode> nodes, IReadOnlyList<BranchScope> scope)
	{
		private readonly List<IniNode> _snapshot = nodes.ToList();
		private IEnumerator<IniBranch>? _branches;
		private int _next;

		public List<IniNode> Nodes { get; } = nodes;

		public IReadOnlyList<BranchScope> Scope { get; } = scope;

		public IniConditional? Block { get; private set; }

		public void Enter(IniConditional block)
		{
			Block = block;
			_branches = block.Branches.GetEnumerator();
		}

		public IniBranch? NextBranch()
		{
			if (_branches is null)
				return null;

			if (_branches.MoveNext())
				return _branches.Current;

			_branches = null;
			return null;
		}

		public bool NextNode(out IniNode node)
		{
			node = null!;
			if (_next >= _snapshot.Count)
				return false;

			node = _snapshot[_next++];
			return true;
		}
	}

	private static IEnumerable<IniBranch> Branches(List<IniNode> nodes) =>
		nodes.OfType<IniConditional>().SelectMany(b => b.Branches).SelectMany(b => Branches(b.Body).Prepend(b));

	private static void PruneEmptyBlocks(List<IniNode> nodes)
	{
		foreach (var block in nodes.OfType<IniConditional>())
		{
			foreach (var branch in block.Branches)
				PruneEmptyBlocks(branch.Body);
		}

		nodes.RemoveAll(n => n is IniConditional block && block.Branches.All(b => !HasEntries(b.Body)));
	}

	public static bool HasEntries(List<IniNode> nodes) =>
		nodes.Any(n => n is IniEntry || (n is IniConditional block && block.Branches.Any(b => HasEntries(b.Body))));
}
