using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

internal sealed class StringTable
{
	private readonly List<string> _items;
	private readonly Dictionary<string, int> _indices = new(StringComparer.Ordinal);

	private StringTable(List<string> items)
	{
		_items = items;
		for (var i = 0; i < items.Count; i++)
			_indices.TryAdd(items[i], i);
	}

	public static StringTable Sorted(IEnumerable<string> strings) => new([.. strings.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)]);

	public int Index(string text) => _indices[text];

	public string this[int index] => (uint)index < (uint)_items.Count ? _items[index] : throw ByteCursor.Corrupt("A string index in the fixer data is out of range.");

	public void Write(ByteSink sink)
	{
		sink.Number(_items.Count);
		foreach (var item in _items)
			sink.Text(item);
	}

	public static StringTable Read(ByteCursor cursor)
	{
		var items = new List<string>();
		for (var remaining = cursor.Count(); remaining > 0; remaining--)
			items.Add(cursor.Text());

		return new StringTable(items);
	}
}
