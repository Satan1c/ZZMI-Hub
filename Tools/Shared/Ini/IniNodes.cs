using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.Shared.Ini;

public static class IniNodes
{
	public static IniEntry Fresh(IniEntry entry) => new(entry.Key, entry.Value, [.. entry.Modifiers]);

	public static void AddToEnd(List<IniNode> nodes, IEnumerable<IniNode> added)
	{
		var at = nodes.FindLastIndex(n => n is not IniBlank) + 1;
		nodes.InsertRange(at, added);
	}

	public static void AddBeforeTail(List<IniNode> nodes, IniNode node) => nodes.Insert(TailStart(nodes), node);

	public static void MoveTail(IniSection source, IniSection target)
	{
		var at = TailStart(source.Body);
		target.Body.AddRange(source.Body[at..]);
		source.Body.RemoveRange(at, source.Body.Count - at);
	}

	public static int TailStart(List<IniNode> nodes) =>
		nodes.FindLastIndex(n => n is not (IniBlank or IniComment)) + 1;

	public static void MoveAfter(List<IniNode> nodes, IReadOnlyCollection<IniNode> moved, IniNode anchor)
	{
		nodes.RemoveAll(n => moved.Contains(n));
		nodes.InsertRange(nodes.IndexOf(anchor) + 1, moved);
	}

	public static IniConditional If(string condition, IEnumerable<IniNode> body)
	{
		var branch = new IniBranch(BranchKind.If, condition);
		branch.Body.AddRange(body);

		var block = new IniConditional();
		block.Branches.Add(branch);

		return block;
	}

	public static bool HasEntry(List<IniNode> nodes, string key) => nodes.OfType<IniEntry>().Any(e => e.Is(key));

	public static bool HasKey(IniSection section, string key) => section.Walk().Where(key).Any();

	public static bool OnlyHasKeys(IniSection section, IEnumerable<string> keys) => OnlyHasKeys(section.Body, keys);

	public static bool OnlyHasKeys(IEnumerable<IniNode> nodes, IEnumerable<string> keys) =>
		nodes.All(n => n is IniBlank or IniComment || n is IniEntry e && keys.Any(e.Is));

	public static string? TopLevel(IniSection section, string key) => section.Value(key)?.Trim();

	public static IEnumerable<IniSection> IbParts(IEnumerable<IniSection> sections) => sections.Where(s => TopLevel(s, "ib") is not null);

	public static bool IsNull(string? value) => string.Equals(value?.Trim(), "null", StringComparison.OrdinalIgnoreCase);
}
