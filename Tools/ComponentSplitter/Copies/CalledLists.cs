using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.ComponentSplitter.Copies;

internal static class CalledLists
{
	private const int MaxDepth = 8;

	public static void Inline(ModContext mod, IniSection copy, Func<IniEntry, bool> binds) => Inline(mod, copy.Body, [copy.Name], binds);

	public static bool BindsIndices(IniEntry entry) => entry.Is("ib") || entry.Is("drawindexed");

	private static void Inline(ModContext mod, List<IniNode> nodes, IReadOnlyList<string> path, Func<IniEntry, bool> binds)
	{
		for (var i = 0; i < nodes.Count; i++)
		{
			if (nodes[i] is IniConditional block)
			{
				block.Branches.ForEach(b => Inline(mod, b.Body, path, binds));
				continue;
			}

			if (nodes[i] is not IniEntry run || BindingList(mod, run, path, binds) is not { } list)
				continue;

			var body = Body(list);
			Inline(mod, body, [.. path, list.Name], binds);

			nodes.RemoveAt(i);
			nodes.InsertRange(i, body);
			i += body.Count - 1;
		}
	}

	private static List<IniNode> Body(IniSection list)
	{
		var body = list.Body.Select(n => n.Clone()).ToList();
		while (body[^1] is IniBlank or IniComment)
			body.RemoveAt(body.Count - 1);

		return body;
	}

	private static IniSection? BindingList(ModContext mod, IniEntry run, IReadOnlyList<string> path, Func<IniEntry, bool> binds)
	{
		if (!run.Is("run") || path.Count > MaxDepth || mod.ResolveSection(run.ValueCode)?.Section is not { } list)
			return null;

		var binding = mod.NamespaceAnalysis.Expand(list).Any(e => binds(e.Entry));
		return binding && !path.Contains(list.Name, StringComparer.OrdinalIgnoreCase) ? list : null;
	}
}
