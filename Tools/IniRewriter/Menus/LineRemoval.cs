using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.IniRewriter.Menus;

internal static class LineRemoval
{
	public static void Detach(List<IniNode> container, IniNode line)
	{
		var at = container.IndexOf(line);
		var start = at;
		while (start > 0 && container[start - 1] is IniComment)
			start--;

		container.RemoveRange(start, at - start + 1);

		var joined = start > 0 && start < container.Count && container[start - 1] is IniBlank && container[start] is IniBlank;
		if (joined)
			container.RemoveAt(start);
	}
}
