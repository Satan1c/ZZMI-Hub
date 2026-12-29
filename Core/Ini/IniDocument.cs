using System.Text;
using ZZMI_Hub.Core.Ini.Parsing;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Ini.Writing;

namespace ZZMI_Hub.Core.Ini;

public sealed class IniDocument
{
	public string? Path { get; set; }

	public List<IniNode> Preamble { get; } = [];

	public SectionList Sections { get; } = [];

	public List<IniNode> Epilogue { get; } = [];

	public string NewLine { get; set; } = "\r\n";

	public bool HasByteOrderMark { get; set; }

	public bool EndsWithNewLine { get; set; } = true;

	public List<IniDiagnostic> Diagnostics { get; } = [];

	public string? Namespace =>
		Preamble.OfType<IniEntry>().FirstOrDefault(e => e.Is("namespace"))?.ValueCode;

	public const int MaxNesting = 256;

	private readonly SectionIndex _index = new();

	public IniSection? Find(string name) => _index.Find(Sections, name);

	public IEnumerable<IniSection> OfKind(IniSectionKind kind) => Sections.Where(s => s.Kind == kind);

	public void InsertAfter(IniSection? anchor, IniSection section)
	{
		var index = anchor is null ? -1 : Sections.IndexOf(anchor);
		Sections.Insert(index < 0 ? Sections.Count : index + 1, section);
	}

	public void Rename(IniSection section, string name)
	{
		section.Rename(name);
		Sections.NameChanged();
	}

	public IniDocument Copy()
	{
		var copy = new IniDocument { Path = Path, NewLine = NewLine, HasByteOrderMark = HasByteOrderMark, EndsWithNewLine = EndsWithNewLine };
		copy.Preamble.AddRange(Preamble.Select(node => node.Clone(asNew: false)));
		copy.Sections.AddRange(Sections.Select(section => section.CopyForOtherDocument()));
		copy.Epilogue.AddRange(Epilogue.Select(node => node.Clone(asNew: false)));
		copy.Diagnostics.AddRange(Diagnostics);

		return copy;
	}

	public IniDocument CopyForPreview()
	{
		var copy = Copy();
		LineNumbers.Update(copy);

		return copy;
	}

	public static IniDocument Parse(string text, string? path = null) => IniParser.Parse(text, path);

	public static IniDocument Load(string path)
	{
		IniEvents.Log.Read(path);

		return FromBytes(File.ReadAllBytes(path), path);
	}

	public static IniDocument FromBytes(byte[] bytes, string path)
	{
		var document = Parse(Decode(bytes, out var bom), path);
		document.HasByteOrderMark = bom;
		return document;
	}

	public static string Decode(byte[] bytes, out bool hasByteOrderMark)
	{
		var preamble = Encoding.UTF8.Preamble;
		hasByteOrderMark = bytes.AsSpan().StartsWith(preamble);
		return IniEncoding.Decode(hasByteOrderMark ? bytes.AsSpan(preamble.Length) : bytes);
	}

	public string ToText(IniWriterOptions? options = null) =>
		new IniWriter(options ?? new IniWriterOptions()).Write(this);

	public List<string> ToLines(IniWriterOptions? options = null) =>
		new IniWriter(options ?? new IniWriterOptions()).Lines(this);

	public byte[] ToBytes(IniWriterOptions? options = null)
	{
		var text = IniEncoding.Encode(ToText(options));
		return HasByteOrderMark ? [.. Encoding.UTF8.Preamble, .. text] : text;
	}
}
