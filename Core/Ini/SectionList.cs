using System.Collections.ObjectModel;

namespace ZZMI_Hub.Core.Ini;

public sealed class SectionList : Collection<IniSection>
{
	internal int Version { get; private set; }

	internal void NameChanged() => Version++;

	public void AddRange(IEnumerable<IniSection> sections)
	{
		foreach (var section in sections.ToList())
			Add(section);
	}

	public int RemoveAll(Predicate<IniSection> match)
	{
		// A Collection<T> created without arguments always wraps a List<T>.
		var removed = ((List<IniSection>)Items).RemoveAll(match);
		if (removed > 0)
			Version++;

		return removed;
	}

	protected override void InsertItem(int index, IniSection item)
	{
		if (index != Count)
			Version++;

		base.InsertItem(index, item);
	}

	protected override void RemoveItem(int index)
	{
		Version++;
		base.RemoveItem(index);
	}

	protected override void SetItem(int index, IniSection item)
	{
		Version++;
		base.SetItem(index, item);
	}

	protected override void ClearItems()
	{
		Version++;
		base.ClearItems();
	}
}
