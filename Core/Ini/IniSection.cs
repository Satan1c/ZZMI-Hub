using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini;

public sealed class IniSection(string name)
{
	public string Name { get; private set { field = value; Kind = IniSectionKinds.Classify(value); } } = name;

	public IniSectionKind Kind { get; private set; } = IniSectionKinds.Classify(name);

	public List<IniComment> LeadingComments { get; } = [];

	public List<IniNode> Body { get; } = [];

	public string HeaderSuffix { get; set { field = value; Source?.Touch(); } } = "";

	public int Line { get; set; }

	public SourceLine? Source { get; init; }

	internal void Rename(string name)
	{
		if (Source is { Edited: false } source)
		{
			if (!source.Text.Contains(']'))
				source.Touch();
			else
				source.Replace(source.Text.IndexOf(Name, source.Text.IndexOf('['), StringComparison.Ordinal), Name.Length, name);
		}

		Name = name;
	}

	public bool Is(string name) => Name.Equals(name, StringComparison.OrdinalIgnoreCase);

	public IniSection Clone(string? newName = null) =>
		WithLinesOfThis(new IniSection(newName ?? Name) { Line = Line, HeaderSuffix = HeaderSuffix }, asNew: true);

	internal IniSection CopyForOtherDocument() =>
		WithLinesOfThis(new IniSection(Name) { Line = Line, HeaderSuffix = HeaderSuffix, Source = Source?.Clone(asNew: false) }, asNew: false);

	private IniSection WithLinesOfThis(IniSection copy, bool asNew)
	{
		copy.LeadingComments.AddRange(LeadingComments.Select(comment => comment.Clone(asNew)));
		copy.Body.AddRange(Body.Select(node => node.Clone(asNew)));

		return copy;
	}

	public override string ToString() => $"[{Name}]";
}
