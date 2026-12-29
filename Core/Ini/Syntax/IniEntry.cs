namespace ZZMI_Hub.Core.Ini.Syntax;

public sealed class IniEntry(string key, string? value, IReadOnlyList<string>? modifiers = null) : IniNode
{
	public static readonly IReadOnlyList<string> KnownModifiers = ["pre", "post", "local", "global", "persist", "locked"];

	private string _key = key;
	private string? _value = value;

	public IReadOnlyList<string> Modifiers
	{
		get;
		set
		{
			if (field.SequenceEqual(value, StringComparer.OrdinalIgnoreCase))
				return;

			field = value;
			MarkEdited();
		}
	} = modifiers ?? [];

	public string Key
	{
		get => _key;
		set
		{
			if (_key.Equals(value, StringComparison.OrdinalIgnoreCase))
				return;

			_key = value;
			MarkEdited();
		}
	}

	public void Respell(string key)
	{
		if (Source is { Edited: false } source)
			source.Replace(KeyStart(source.Text), _key.Length, key);

		_key = key;
	}

	public string? Value
	{
		get => _value;
		set
		{
			if (_value == value)
				return;

			_value = value;
			MarkEdited();
		}
	}

	public void ReplaceInValue(int start, int length, string with)
	{
		if (Source is { Edited: false } source)
			source.Replace(ValueStart(source.Text) + start, length, with);

		_value = _value![..start] + with + _value[(start + length)..];
	}

	public bool NormaliseSpacing()
	{
		if (Source is not { Edited: false } source || Value is not { Length: > 0 })
			return false;

		var at = source.Text.IndexOf('=');
		if (at <= 0 || (char.IsWhiteSpace(source.Text[at - 1]) && char.IsWhiteSpace(source.Text[at + 1])))
			return false;

		MarkEdited();
		return true;
	}

	private static int ValueStart(string text)
	{
		var at = text.IndexOf('=') + 1;
		while (char.IsWhiteSpace(text[at]))
			at++;

		return at;
	}

	public string ValueCode => Value ?? string.Empty;

	public int InlineCommentStart
	{
		get
		{
			var inQuotes = false;
			for (var i = 0; i < (Value?.Length ?? 0); i++)
			{
				if (Value![i] == '"')
					inQuotes = !inQuotes;
				else if (Value[i] == ';' && !inQuotes)
					return i;
			}

			return -1;
		}
	}

	public bool Is(string key) => Key.Equals(key, StringComparison.OrdinalIgnoreCase);

	public override IniEntry Clone(bool asNew = true) => new(Key, Value, [.. Modifiers]) { Line = Line, Source = Source?.Clone(asNew) };

	public override string ToString()
	{
		var key = Modifiers.Count == 0 ? Key : string.Join(' ', Modifiers) + " " + Key;
		return Value is null ? key : $"{key} = {Value}";
	}

	private int KeyStart(string text)
	{
		var at = text.Length - text.TrimStart().Length;
		for (var i = 0; i < Modifiers.Count; i++)
		{
			while (!char.IsWhiteSpace(text[at]))
				at++;

			while (char.IsWhiteSpace(text[at]))
				at++;
		}

		return at;
	}
}
