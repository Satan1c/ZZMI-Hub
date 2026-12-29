using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Data.Glow.Layouts;

namespace ZZMI_Hub.Data.Glow.Checks;

internal static class BranchChecks
{
	private static readonly IReadOnlyDictionary<int, string> NoSlots = new Dictionary<int, string>();

	public static IEnumerable<Finding> Of(List<IniNode> body)
	{
		for (var i = 0; i < body.Count; i++)
		{
			if (body[i] is not IniConditional block)
				continue;

			foreach (var finding in Unnamed(body, i, block).Concat(Dead(block)))
				yield return finding;

			foreach (var finding in block.Branches.SelectMany(branch => Of(branch.Body)))
				yield return finding;
		}
	}

	private static IEnumerable<Finding> Unnamed(List<IniNode> body, int blockIndex, IniConditional block) =>
		block.Branches
			.Select((branch, index) => (branch, index))
			.Where(item => BranchSlots.Of(item.branch.Body, NoSlots).Count > 0
				&& Parser.NameAbove(body, blockIndex, block, item.index) is null)
			.Select(item => new Finding(item.branch.Line, Message.Of(MessageCode.GlowBranchUnnamed, Describe(item.branch))));

	private static IEnumerable<Finding> Dead(IniConditional block)
	{
		var seen = new Dictionary<string, int>(StringComparer.Ordinal);

		foreach (var branch in block.Branches.Where(branch => branch.Condition is not null))
		{
			var condition = Normalise(branch.Condition!);
			if (branch.Kind == BranchKind.ElseIf && seen.TryGetValue(condition, out var earlier))
				yield return new Finding(branch.Line, Message.Of(MessageCode.GlowBranchDead, condition, earlier));
			else
				seen.TryAdd(condition, branch.Line);
		}
	}

	private static string Normalise(string condition) =>
		string.Join(' ', condition.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

	private static string Describe(IniBranch branch) => branch.Kind switch
	{
		BranchKind.If => "if " + Normalise(branch.Condition!),
		BranchKind.ElseIf => "elif " + Normalise(branch.Condition!),
		_ => "else",
	};
}
