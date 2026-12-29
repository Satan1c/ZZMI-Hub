using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Runs;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Tree;

internal sealed class Emitter(StateSpace space, IReadOnlyList<Item> items, Conditions conditions)
{
	private readonly HashSet<int> _placed = [];

	public List<IniNode> Emit(IReadOnlyList<TreeNode> nodes)
	{
		var emitted = nodes.Select(n => (Skip: n is TreeLine line && items[line.Item].Skip, Node: One(n))).ToList();

		return [.. emitted.Where(e => e.Skip).Select(e => e.Node), .. emitted.Where(e => !e.Skip).Select(e => e.Node)];
	}

	private IniNode One(TreeNode node) => node is TreeLine line ? Line(line.Item) : Chain((TreeChain)node);

	private IniNode Line(int item) => _placed.Add(item) ? items[item].Node : items[item].Node.Clone();

	private IniConditional Chain(TreeChain chain)
	{
		var block = new IniConditional();

		for (var i = 0; i < chain.Groups.Count; i++)
		{
			var kind = i == 0 ? BranchKind.If : chain.HasElse && i == chain.Groups.Count - 1 ? BranchKind.Else : BranchKind.ElseIf;
			var condition = kind == BranchKind.Else ? null : Condition(chain.Variable, chain.Groups[i].Mask, chain.Groups.Count == 1);
			var branch = new IniBranch(kind, condition);

			branch.Body.AddRange(Emit(chain.Groups[i].Body.Nodes));
			block.Branches.Add(branch);
		}

		return block;
	}

	private string Condition(int variable, ulong mask, bool alone)
	{
		var name = space.Texts[variable];
		var domain = space.Domains[variable];
		var inside = Enumerable.Range(0, domain.Length).Where(v => (mask >> v & 1) == 1).ToList();
		var outside = Enumerable.Range(0, domain.Length).Except(inside).ToList();

		var text = alone && outside.Count < inside.Count
			? string.Join(" && ", outside.Select(v => $"{name} != {StateSpace.Number(domain[v])}"))
			: string.Join(" || ", inside.Select(v => $"{name} == {StateSpace.Number(domain[v])}"));

		return conditions.Normalise(text) ?? text;
	}
}
