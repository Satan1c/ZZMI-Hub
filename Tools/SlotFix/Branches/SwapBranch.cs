using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.SlotFix.Branches;

internal sealed partial record SwapBranch(string Path, List<IniNode> Body)
{
	[GeneratedRegex(@"\s+")]
	private static partial Regex SpacesRegex();

	public static List<SwapBranch> Of(List<IniNode> nodes) => [.. Collect(nodes, "")];

	private static IEnumerable<SwapBranch> Collect(List<IniNode> nodes, string path)
	{
		yield return new SwapBranch(path, nodes);

		foreach (var block in nodes.OfType<IniConditional>())
		{
			var chain = string.Join(" | ", block.Branches.Select(Condition));

			for (var at = 0; at < block.Branches.Count; at++)
			{
				foreach (var inner in Collect(block.Branches[at].Body, $"{path}/{chain}#{at}"))
					yield return inner;
			}
		}
	}

	private static string Condition(IniBranch branch) =>
		branch.Condition is null ? "else" : SpacesRegex().Replace(branch.Condition.Trim(), " ").ToLowerInvariant();
}
