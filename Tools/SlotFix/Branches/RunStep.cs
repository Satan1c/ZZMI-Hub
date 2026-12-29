using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.SlotFix.Branches;

internal sealed class RunStep(IniNode node, List<IniNode> body, RunStep? outer, bool isConditional, bool isListed)
{
	public IniNode Node => node;

	public bool IsConditional => isConditional;

	public bool IsListed => isListed;

	public bool Draws => Node is IniEntry entry && entry.Key.StartsWith("draw", StringComparison.OrdinalIgnoreCase);

	public static IEnumerable<RunStep> Of(ModContext mod, List<IniNode> body)
	{
		var seen = new HashSet<(IniSection List, bool Conditional)>();

		return DepthFirst.Walk(Steps(body, null, false, false), step => step.Inner(mod, seen));
	}

	public IEnumerable<IniNode> Ahead()
	{
		var levels = new Stack<IEnumerable<IniNode>>();
		for (var step = this; step is not null; step = step.Outer)
			levels.Push(step.Earlier());

		return levels.SelectMany(level => level);
	}

	private RunStep? Outer => outer;

	private IEnumerable<IniNode> Earlier() => body.TakeWhile(n => n != node);

	private static IEnumerable<RunStep> Steps(List<IniNode> body, RunStep? outer, bool conditional, bool listed) =>
		body.Select(node => new RunStep(node, body, outer, conditional, listed));

	private IEnumerable<RunStep> Inner(ModContext mod, HashSet<(IniSection List, bool Conditional)> seen) => Node switch
	{
		IniConditional block => block.Branches.SelectMany(b => Steps(b.Body, this, true, IsListed)),
		IniEntry entry when PartDrawSite.ListOf(mod, entry) is { } list && seen.Add((list, IsConditional)) => Steps(list.Body, this, IsConditional, true),
		_ => [],
	};
}
