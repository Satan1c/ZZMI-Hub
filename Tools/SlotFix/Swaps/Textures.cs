using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.SlotFix.Swaps;

internal sealed partial class TextureSwaps(IniDocument ini)
{
	private static readonly string[] TopKeys = ["hash", "match_priority", "this"];

	private readonly record struct Shape(Func<IniEntry, bool> IsLeaf, string[] Keys, bool NeedsCondition);

	private static readonly Shape ThisShape = new(e => e.Is("this"), TopKeys, true);
	private static readonly Shape RegisterShape = new(e => SlotTexture.IsRegister(e.Key), [], false);

	[GeneratedRegex(@"^[\s\d.()=!<>&|+\-*/%]*$")]
	private static partial Regex PlainRegex();

	private readonly Dictionary<IniSection, List<IniNode>?> _trees = [];
	private HashSet<string>? _globals;

	public List<IniNode>? Of(IniSection section)
	{
		if (!_trees.TryGetValue(section, out var tree))
			_trees[section] = tree = Read(section, ThisShape);

		return tree;
	}

	public RegisterSwap? OfRegister(IniSection list)
	{
		if (Read(list, RegisterShape) is not { } tree)
			return null;

		var registers = Leaves(tree).Select(e => e.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

		return registers is [var only] ? new RegisterSwap(only, tree) : null;
	}

	private static IEnumerable<IniEntry> Leaves(List<IniNode> nodes) =>
		nodes.OfType<IniEntry>().Concat(nodes.OfType<IniConditional>().SelectMany(c => c.Branches).SelectMany(b => Leaves(b.Body)));

	public bool IsLeft(IniSection section) =>
		Of(section) is null && section.Walk().Any(e => e.Container != section.Body && e.Entry.Is("this"));

	private List<IniNode>? Read(IniSection section, Shape shape)
	{
		var nodes = Significant(section.Body);
		var plain = nodes.All(n => n is IniConditional || n is IniEntry e && (shape.IsLeaf(e) || shape.Keys.Any(e.Is)));
		if (!plain || shape.NeedsCondition && !nodes.OfType<IniConditional>().Any())
			return null;

		var tree = nodes.Where(n => n is IniConditional || n is IniEntry e && shape.IsLeaf(e)).ToList();

		return tree.Count > 0 && ValidNodes(tree, shape) ? tree : null;
	}

	private bool ValidNodes(List<IniNode> nodes, Shape shape)
	{
		var thisLines = nodes.OfType<IniEntry>().ToList();
		var onlySwaps = nodes.All(n => n is IniConditional || n is IniEntry e && shape.IsLeaf(e) && SlotTexture.IsUsable(e.Value));

		return onlySwaps && thisLines.Count <= 1 && nodes.OfType<IniConditional>().All(c => c.Branches.All(b => ValidBranch(b, shape)));
	}

	private bool ValidBranch(IniBranch branch, Shape shape) =>
		(branch.Condition is null || InScope(branch.Condition)) && ValidNodes(Significant(branch.Body), shape);

	private static List<IniNode> Significant(List<IniNode> body) => [.. body.Where(n => n is not (IniBlank or IniComment))];

	private bool InScope(string condition)
	{
		var names = IniVariables.Names(condition).ToList();
		var visible = names.All(n => n.StartsWith(@"$\", StringComparison.Ordinal) || Globals().Contains(n));

		return names.Count > 0 && visible && PlainRegex().IsMatch(WithoutVariables(condition));
	}

	private static string WithoutVariables(string text) =>
		IniVariables.Ranges(text).Reverse().Aggregate(text, (rest, r) => rest.Remove(r.Start.Value, r.End.Value - r.Start.Value));

	private HashSet<string> Globals() =>
		_globals ??= ini.Variables().Where(v => v.Role == VariableRole.Global).Select(v => v.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
}
