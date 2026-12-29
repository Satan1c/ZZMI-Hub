using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Lines;

public sealed partial class ListCommaRule : IIniRule
{
	[GeneratedRegex(@"^(?<list>-?\d+(?:\.\d+)?(?:\s*,\s*-?\d+(?:\.\d+)?)*)\s*,\s*$")]
	private static partial Regex TrailingCommaRegex();

	public void Apply(ModContext mod, string step, bool fix)
	{
		if (!fix)
			return;

		var dropped = 0;
		foreach (var scoped in mod.Ini.Walk().Where(s => s.Entry.Key.StartsWith('$')))
		{
			var match = TrailingCommaRegex().Match(scoped.Entry.ValueCode);
			if (!match.Success)
				continue;

			scoped.Entry.Value = match.Groups["list"].Value;
			dropped++;
		}

		if (dropped > 0)
			mod.IniEdited(step, null, MessageCode.ListCommasDropped, dropped);
	}
}
