namespace ZZMI_Hub.Core.Ini;

internal sealed class SectionIndex
{
	private readonly Dictionary<string, IniSection> _byName = new(StringComparer.OrdinalIgnoreCase);
	private int _version;
	private int _indexed;

	public IniSection? Find(SectionList sections, string name)
	{
		if (_version != sections.Version)
		{
			_byName.Clear();
			_indexed = 0;
			_version = sections.Version;
		}

		for (; _indexed < sections.Count; _indexed++)
			_byName.TryAdd(sections[_indexed].Name, sections[_indexed]);

		return name is null ? null : _byName.GetValueOrDefault(name);
	}
}
