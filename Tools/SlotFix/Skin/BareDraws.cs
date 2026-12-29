using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix.Skin;

internal sealed class BareDraws(ModContext mod, TextureFamily family, List<List<IniNode>> flattened)
{
	private enum FirstLine { None, Map, Draw }

	private readonly HashSet<IniSection> _open = [];
	private FirstLine _first;

	public bool Exist(IniSection part)
	{
		_open.Add(part);
		DepthFirst.Run((Section: part, part.Body), at => Search(at.Section, at.Body));

		return _first == FirstLine.Draw || _first == FirstLine.None && !IsSkipped(part);
	}

	private static bool IsSkipped(IniSection part) => "skip".Equals(part.Setting("handling")?.Trim(), StringComparison.OrdinalIgnoreCase);

	private IEnumerable<(IniSection Section, List<IniNode> Body)> Search(IniSection section, List<IniNode> body)
	{
		_first = FirstLine.None;

		foreach (var node in body)
		{
			foreach (var inner in node is IniConditional block ? InBranches(section, block) : InEntry(section, body, node as IniEntry))
				yield return inner;

			if (_first != FirstLine.None)
				yield break;
		}
	}

	private IEnumerable<(IniSection Section, List<IniNode> Body)> InBranches(IniSection section, IniConditional block)
	{
		var alwaysMap = block.Else is not null;

		foreach (var branch in block.Branches)
		{
			yield return (section, branch.Body);

			if (_first == FirstLine.Draw)
				yield break;

			alwaysMap &= _first == FirstLine.Map;
		}

		_first = alwaysMap ? FirstLine.Map : FirstLine.None;
	}

	private IEnumerable<(IniSection Section, List<IniNode> Body)> InEntry(IniSection section, List<IniNode> body, IniEntry? entry)
	{
		if (entry is null)
			yield break;

		_first = PartDrawSite.IsDraw(entry) ? FirstLine.Draw
			: NormalMapLines.Binds(entry) || GetsFlat(entry, section, body) ? FirstLine.Map
			: FirstLine.None;
		if (_first != FirstLine.None || PartDrawSite.ListOf(mod, entry) is not { } list || !_open.Add(list))
			yield break;

		yield return (list, list.Body);
		_open.Remove(list);
	}

	private bool GetsFlat(IniEntry entry, IniSection section, List<IniNode> body) => flattened.Contains(body) && family.Reaches(mod, section, entry);
}
