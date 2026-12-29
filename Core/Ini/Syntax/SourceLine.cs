namespace ZZMI_Hub.Core.Ini.Syntax;

public sealed class SourceLine(string text)
{
	private bool _rewritten;

	public string Text { get; private set; } = text;

	public string Indent { get; } = text[..(text.Length - text.TrimStart().Length)];

	public bool Edited { get; private set; }

	public bool Untouched => !Edited && !_rewritten;

	public void Touch() => Edited = true;

	public void Replace(int start, int length, string with)
	{
		var replaced = Text[..start] + with + Text[(start + length)..];
		_rewritten |= replaced != Text;
		Text = replaced;
	}

	public SourceLine Clone(bool asNew = true) => new(Text) { Edited = Edited, _rewritten = asNew || _rewritten };

	public SourceLine Rewritten() => new(Text) { Edited = true };
}
