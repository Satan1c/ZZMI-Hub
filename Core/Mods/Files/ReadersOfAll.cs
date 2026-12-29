namespace ZZMI_Hub.Core.Mods.Files;

internal sealed class ReadersOfAll
{
	private readonly Dictionary<string, int> _changed = new(ModFiles.PathComparer);
	private readonly Dictionary<string, int> _readers = new(ModFiles.PathComparer);

	public void NoteChange(string ini) => _changed.TryAdd(ini, _changed.Count);

	public void NoteRead(string reader) => _readers[reader] = _changed.Count;

	public bool Has(string reader) => _readers.ContainsKey(reader);

	public IEnumerable<string> Of(string ini) =>
		_changed.TryGetValue(ini, out var position)
			? _readers.Where(reader => reader.Value > position && !ModFiles.PathComparer.Equals(reader.Key, ini)).Select(reader => reader.Key)
			: [];

	public void Clear()
	{
		_changed.Clear();
		_readers.Clear();
	}
}
