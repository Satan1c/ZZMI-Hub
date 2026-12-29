using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.Shared.Ini.Unused;

public static class SectionRemoval
{
	public static void Remove(IniDocument ini, IniSection section)
	{
		var at = ini.Sections.IndexOf(section);
		TakeOut(ini, section, Tail(section));

		if (at == 0 || at < ini.Sections.Count || (ini.Epilogue.Count > 0 && ini.Epilogue[0] is not IniBlank))
			return;

		var body = ini.Sections[at - 1].Body;
		while (body.Count > 0 && body[^1] is IniBlank)
			body.RemoveAt(body.Count - 1);
	}

	public static void RemoveUnused(IniDocument ini, IniSection section) =>
		TakeOut(ini, section, Tail(section).SkipWhile(n => n is not IniBlank).ToList());

	private static void TakeOut(IniDocument ini, IniSection section, List<IniNode> tail)
	{
		var at = ini.Sections.IndexOf(section);
		ini.Sections.RemoveAt(at);

		if (!tail.Any(n => n is IniComment))
			return;

		var before = at == 0 ? ini.Preamble : ini.Sections[at - 1].Body;
		before.AddRange(before.Count > 0 && before[^1] is IniBlank ? tail.SkipWhile(n => n is IniBlank) : tail);
	}

	private static List<IniNode> Tail(IniSection section) => section.Body[IniNodes.TailStart(section.Body)..];
}
