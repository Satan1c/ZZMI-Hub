namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Tree;

internal abstract record TreeNode
{
	public abstract string Key { get; }

	public abstract int First { get; }
}

internal sealed record TreeLine(int Item, int Class) : TreeNode
{
	public override string Key => "L" + Class;

	public override int First => Item;
}

internal sealed record TreeChain(int Variable, IReadOnlyList<TreeGroup> Groups, bool HasElse) : TreeNode
{
	public override string Key =>
		$"C{Variable}{(HasElse ? 'e' : 'n')}({string.Join('|', Groups.Select(g => g.Mask.ToString("x") + ":" + g.Body.Key))})";

	public override int First => Groups.Min(g => g.Body.First);
}

internal sealed record TreeGroup(ulong Mask, BuiltTree Body);

internal sealed record BuiltTree(IReadOnlyList<TreeNode> Nodes, int Cost)
{
	public static readonly BuiltTree Empty = new([], 0);

	public string Key { get; } = string.Join(',', Nodes.Select(n => n.Key));

	public int First => Nodes.Select(n => n.First).DefaultIfEmpty(int.MaxValue).Min();

	public BuiltTree Then(BuiltTree next) => next.Nodes.Count == 0 ? this : new([.. Nodes, .. next.Nodes], Cost + next.Cost);
}
