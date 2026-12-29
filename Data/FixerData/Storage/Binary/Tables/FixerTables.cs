using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

internal sealed class FixerTables
{
	private readonly Dictionary<string, int> _slotSetIndices;
	private readonly Dictionary<string, int> _layoutSetIndices;

	public FixerTables(
		string source,
		StringTable characterNames,
		StringTable componentNames,
		StringTable slotKeys,
		IReadOnlyList<int[]> slotSets,
		StringTable layoutStrings,
		IReadOnlyList<int[][]> layoutSets)
	{
		Source = source;
		CharacterNames = characterNames;
		ComponentNames = componentNames;
		SlotKeys = slotKeys;
		SlotSets = slotSets;
		LayoutStrings = layoutStrings;
		LayoutSets = layoutSets;
		_slotSetIndices = Indices(slotSets.Select(SetKey));
		_layoutSetIndices = Indices(layoutSets.Select(LayoutSetKey));
	}

	public string Source { get; }

	public StringTable CharacterNames { get; }

	public StringTable ComponentNames { get; }

	public StringTable SlotKeys { get; }

	public IReadOnlyList<int[]> SlotSets { get; }

	public StringTable LayoutStrings { get; }

	public IReadOnlyList<int[][]> LayoutSets { get; }

	public static string SlotKey(TextureSlot texture) =>
		texture.Slot.Contains('\0') || texture.Extension.Contains('\0')
			? throw Unstorable.Because("texture slot", texture.Slot)
			: texture.Slot + '\0' + texture.Extension;

	public static string SetKey(IEnumerable<int> indices) => string.Join(',', indices);

	public static string LayoutSetKey(IEnumerable<int[]> lists) => string.Join('|', lists.Select(SetKey));

	public int SlotSetOf(IEnumerable<TextureSlot> textures) => _slotSetIndices[SetKey(textures.Select(t => SlotKeys.Index(SlotKey(t))))];

	public int LayoutSetOf(LayoutSet layouts) => _layoutSetIndices[LayoutSetKey(LayoutLists(layouts).Select(list => list.Select(LayoutStrings.Index).ToArray()))];

	public static IEnumerable<IReadOnlyList<string>> LayoutLists(LayoutSet layouts) => [layouts.Position, layouts.Blend, layouts.Texcoord];

	public List<(string Slot, string Extension)> TexturesOf(int slotSet, DecodeBudget budget)
	{
		var keys = SetAt(SlotSets, slotSet);
		budget.Spend(keys.Length);

		return [.. keys.Select(key => SlotKeys[key]).Select(SplitSlotKey)];
	}

	public LayoutSet LayoutsOf(int layoutSet, DecodeBudget budget)
	{
		var set = SetAt(LayoutSets, layoutSet);
		budget.Spend(LayoutSize(set));

		var lists = set.Select(list => list.Select(i => LayoutStrings[i]).ToList()).ToList();
		return new LayoutSet { Position = lists[0], Blend = lists[1], Texcoord = lists[2] };
	}

	public static long LayoutSize(int[][] set) => ModelSize.LayoutWeight(set.Sum(list => (long)list.Length));

	private static (string Slot, string Extension) SplitSlotKey(string key) =>
		key.IndexOf('\0') is var split and >= 0 ? (key[..split], key[(split + 1)..]) : throw ByteCursor.Corrupt("A texture slot in the fixer data has no extension.");

	private static T SetAt<T>(IReadOnlyList<T> sets, int index) =>
		(uint)index < (uint)sets.Count ? sets[index] : throw ByteCursor.Corrupt("A set index in the fixer data is out of range.");

	private static Dictionary<string, int> Indices(IEnumerable<string> keys)
	{
		var indices = new Dictionary<string, int>(StringComparer.Ordinal);
		foreach (var (key, index) in keys.Select((key, index) => (key, index)))
			indices.TryAdd(key, index);

		return indices;
	}
}
