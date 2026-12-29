using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Mods.Analysis;

namespace ZZMI_Hub.Tools.Shared.Ini.Renames;

public readonly record struct CopyOperand(bool IsReference, string Source);

public static partial class CopyOperands
{
	[GeneratedRegex(@"^(?<verb>ref|reference|copy|copy_desc)\s+\S", RegexOptions.IgnoreCase)]
	private static partial Regex OperandRegex();

	public static CopyOperand? Parse(string? valueCode)
	{
		if (valueCode is null || OperandRegex().Match(valueCode.Trim()) is not { Success: true } match)
			return null;

		var verb = match.Groups["verb"].Value;

		return new CopyOperand(verb.StartsWith("ref", StringComparison.OrdinalIgnoreCase), ModAnalysis.ResourceName(valueCode));
	}
}
