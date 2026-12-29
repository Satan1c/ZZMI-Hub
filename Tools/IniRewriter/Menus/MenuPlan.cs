using ZZMI_Hub.Core.Ini;

namespace ZZMI_Hub.Tools.IniRewriter.Menus;

internal sealed class MenuPlan
{
	private readonly List<IniItem> _items;
	private readonly ItemIndex _index;
	private readonly HashSet<IniItem> _model = [];

	private MenuPlan(IniDocument ini, bool keepToggleKeys)
	{
		_items = IniItem.Of(ini);
		_index = new ItemIndex(_items);
		Grow(_items.Where(i => !i.IsFrameLine && i.Section.Kind is IniSectionKind.TextureOverride or IniSectionKind.ShaderOverride or IniSectionKind.ShaderRegex));
		Toggles = [.. ModelReads.Where(v => _index.Writers(v).Any(i => !_model.Contains(i)))];

		ToggleKeys = [.. _items.Where(IsToggleKey)];
		if (keepToggleKeys)
			Grow(ToggleKeys);

		var menu = MenuReach().ToList();
		Menu = menu.Any(i => i.Draws) ? menu : [];
	}

	public HashSet<string> Toggles { get; }

	public List<IniItem> ToggleKeys { get; }

	public List<IniItem> Menu { get; }

	public bool IsModel(IniItem item) => _model.Contains(item);

	public IReadOnlyList<IniItem> Items => _items;

	private HashSet<string> ModelReads => [.. _model.SelectMany(i => i.Reads)];

	public static MenuPlan Of(IniDocument ini, bool keepToggleKeys) => new(ini, keepToggleKeys);

	private void Grow(IEnumerable<IniItem> roots)
	{
		var pending = new Queue<IniItem>(roots.Where(_model.Add));
		while (pending.TryDequeue(out var item))
		{
			foreach (var needed in Needs(item).Where(_model.Add))
				pending.Enqueue(needed);
		}
	}

	private IEnumerable<IniItem> Needs(IniItem item) =>
		_index.Sections(item.Uses)
			.Concat(_index.Fillers(item.Uses))
			.Concat(item.IsFrameLine ? [] : _index.FramesUsing(item.Section.Name))
			.Concat(_index.FramesWriting(item.Reads))
			.Concat(_index.Declarers(item.Reads.Concat(item.Writes)));

	private bool IsToggleKey(IniItem item) =>
		item.Section.Kind == IniSectionKind.Key && !_model.Contains(item) &&
		(item.Writes.Overlaps(Toggles) || Runs(item).Any(r => r.Writes.Overlaps(Toggles))) &&
		!item.Reads.Any(IsMenuState);

	private bool IsMenuState(string variable) =>
		_index.Writers(variable).Any(i => !_model.Contains(i) && !i.IsFrameLine);

	private IEnumerable<IniItem> Runs(IniItem item) => _index.Sections(item.Uses);

	private IEnumerable<IniItem> MenuReach()
	{
		var menu = new HashSet<IniItem>(_items.Where(i =>
			!_model.Contains(i) && (i.IsFrameLine && i.Declares is null || i.Section.Kind is IniSectionKind.Key or IniSectionKind.Preset)));
		var pending = new Queue<IniItem>(menu);
		while (pending.TryDequeue(out var item))
		{
			foreach (var used in _index.Sections(item.Uses).Where(o => !_model.Contains(o) && menu.Add(o)))
				pending.Enqueue(used);
		}

		var menuVariables = menu.SelectMany(i => i.Reads.Concat(i.Writes)).ToHashSet(StringComparer.OrdinalIgnoreCase);
		menu.UnionWith(_items.Where(i => i.Declares is { } v && !_model.Contains(i) && menuVariables.Contains(v)));
		return _items.Where(menu.Contains);
	}
}
