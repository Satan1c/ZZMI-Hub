using ZZMI_Hub.Core.Ini.Writing;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Lines;

public sealed class TabIndentRule : IIniRule
{
	private static readonly IniWriterOptions Tabs = new() { TabIndent = true };

	public void Apply(ModContext mod, string step, bool fix)
	{
		if (!fix)
			return;

		var before = mod.Ini.ToLines();
		mod.IniWriting = Tabs;

		if (!mod.Ini.ToLines(Tabs).SequenceEqual(before))
			mod.IniEdited(step, null, MessageCode.Reindented);
	}
}
