using System.Text.RegularExpressions;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.Shared.Planning;

internal sealed record MovedNumber(string Part, bool IsCount, int Old, int New);

internal sealed record MovedCondition(string Text, IReadOnlyList<MovedNumber> Numbers);

internal sealed partial class RangeConditions(ComponentSnapshot old, ComponentSnapshot latest)
{
	private const string Operands = "(?:first_index|index_count)";

	private readonly List<MovedPart> _parts = [.. old.Parts.Select(part => new MovedPart(part, ComponentHashes.Part(latest, part.Class)))];

	private sealed record MovedPart(PartSnapshot Old, PartSnapshot? New)
	{
		public bool HasMoved => New?.FirstIndex != Old.FirstIndex || New.IndexCount != Old.IndexCount;
	}

	public bool HaveMoved => _parts.Any(part => part.HasMoved);

	[GeneratedRegex($@"(?<![$\\\w]){Operands}\b", RegexOptions.IgnoreCase)]
	private static partial Regex OperandRegex();

	[GeneratedRegex($@"(?<=(?:^|\(|&&|\|\|)\s*)(?<operand>{Operands})\s*[=!]=\s*(?<number>[0-9]{{1,9}})(?=\s*(?:$|\)|&&|\|\|))", RegexOptions.IgnoreCase)]
	private static partial Regex ComparisonRegex();

	public static bool Reads(string condition) => OperandRegex().IsMatch(condition);

	public MovedCondition? Move(string condition)
	{
		var comparisons = ComparisonRegex().Matches(condition).ToList();
		if (comparisons.Count != OperandRegex().Count(condition))
			return null;

		var named = NamedPart(condition, comparisons);
		var numbers = comparisons.Select(comparison => Move(comparison, named)).OfType<MovedNumber>().ToList();

		return numbers.Count == comparisons.Count ? new MovedCondition(Write(condition, comparisons, numbers), numbers) : null;
	}

	private MovedPart? NamedPart(string condition, List<Match> comparisons) =>
		!condition.Contains("||") && !condition.Contains('!') && comparisons.Where(c => !IsCount(c)).ToList() is [var first]
			? StartingAt(Number(first))
			: null;

	private MovedNumber? Move(Match comparison, MovedPart? named)
	{
		var number = Number(comparison);

		if (IsCount(comparison))
			return MoveCount(number, named);

		return StartingAt(number) is { New: { } moved } ? new MovedNumber(moved.Class, false, number, moved.FirstIndex) : null;
	}

	private MovedNumber? MoveCount(int count, MovedPart? named)
	{
		var parts = _parts.Where(part => part.Old.IndexCount == count && (named is null || part == named)).ToList();
		if (parts.Select(part => part.New?.IndexCount).Distinct().ToList() is not [{ } moved])
			return null;

		if (named is null && latest.Parts.Count(part => part.IndexCount == moved) != parts.Count)
			return null;

		return new MovedNumber(parts[0].Old.Class, true, count, moved);
	}

	private MovedPart? StartingAt(int firstIndex) => _parts.FirstOrDefault(part => part.Old.FirstIndex == firstIndex);

	private static bool IsCount(Match comparison) => comparison.Groups["operand"].Value.Equals("index_count", StringComparison.OrdinalIgnoreCase);

	private static int Number(Match comparison) => int.Parse(comparison.Groups["number"].Value);

	private static string Write(string condition, List<Match> comparisons, List<MovedNumber> numbers)
	{
		foreach (var (comparison, number) in comparisons.Zip(numbers).Reverse())
		{
			var place = comparison.Groups["number"];
			condition = condition.Remove(place.Index, place.Length).Insert(place.Index, number.New.ToString());
		}

		return condition;
	}
}
