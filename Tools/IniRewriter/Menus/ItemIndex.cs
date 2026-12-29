using ZZMI_Hub.Core.Ini;

namespace ZZMI_Hub.Tools.IniRewriter.Menus;

internal sealed class ItemIndex
{
	private readonly Dictionary<string, List<IniItem>> _sections;
	private readonly Dictionary<string, List<IniItem>> _fillers;
	private readonly Dictionary<string, List<IniItem>> _framesUsing;
	private readonly Dictionary<string, List<IniItem>> _framesWriting;
	private readonly Dictionary<string, List<IniItem>> _declarers;
	private readonly Dictionary<string, List<IniItem>> _writers;

	public ItemIndex(IReadOnlyList<IniItem> items)
	{
		_sections = By(items.Where(i => !i.IsFrameLine), i => [i.Section.Name]);
		_fillers = By(items.Where(i => i.Section.Kind != IniSectionKind.Key), i => i.Fills);
		_framesUsing = By(items.Where(i => i.IsFrameLine), i => i.Uses);
		_framesWriting = By(items.Where(i => i.IsFrameLine), i => i.Writes);
		_declarers = By(items.Where(i => i.Declares is not null), i => [i.Declares!]);
		_writers = By(items, i => i.Writes);
	}

	public IEnumerable<IniItem> Sections(IEnumerable<string> names) => In(_sections, names);

	public IEnumerable<IniItem> Fillers(IEnumerable<string> resources) => In(_fillers, resources);

	public IEnumerable<IniItem> FramesUsing(string section) => In(_framesUsing, [section]);

	public IEnumerable<IniItem> FramesWriting(IEnumerable<string> variables) => In(_framesWriting, variables);

	public IEnumerable<IniItem> Declarers(IEnumerable<string> variables) => In(_declarers, variables);

	public IEnumerable<IniItem> Writers(string variable) => In(_writers, [variable]);

	private static Dictionary<string, List<IniItem>> By(IEnumerable<IniItem> items, Func<IniItem, IEnumerable<string>> keys)
	{
		var index = new Dictionary<string, List<IniItem>>(StringComparer.OrdinalIgnoreCase);
		foreach (var item in items)
		{
			foreach (var key in keys(item))
				index.ListFor(key).Add(item);
		}

		return index;
	}

	private static IEnumerable<IniItem> In(Dictionary<string, List<IniItem>> index, IEnumerable<string> keys) =>
		keys.SelectMany(key => index.TryGetValue(key, out var list) ? list : []);
}
