using System.Numerics;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Runs;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify.Tree;

internal sealed class Box
{
	private int[]? _cells;

	private Box(ulong[] masks) => Masks = masks;

	public ulong[] Masks { get; }

	public string Key => string.Join(',', Masks);

	public static Box Full(StateSpace space) =>
		new([.. space.Domains.Select(d => d.Length == 64 ? ulong.MaxValue : (1UL << d.Length) - 1)]);

	public Box Fix(int variable, int value)
	{
		var masks = (ulong[])Masks.Clone();
		masks[variable] = 1UL << value;

		return new Box(masks);
	}

	public IEnumerable<int> Values(int variable)
	{
		var mask = Masks[variable];
		while (mask != 0)
		{
			yield return BitOperations.TrailingZeroCount(mask);
			mask &= mask - 1;
		}
	}

	public int[] Cells(StateSpace space) => _cells ??= [.. Enumerable.Range(0, space.Count).Where(cell => Holds(space, cell))];

	private bool Holds(StateSpace space, int cell)
	{
		for (var v = 0; v < Masks.Length; v++)
		{
			if ((Masks[v] >> space.ValueIndex(cell, v) & 1) == 0)
				return false;
		}

		return true;
	}
}
