using System.Text;

namespace ZZMI_Hub.Text;

public sealed record CsvRow(int Line, IReadOnlyList<string> Fields, bool Closed = true);

public static class Csv
{
	public static List<CsvRow> Read(string text)
	{
		var rows = new List<CsvRow>();
		var reader = new Reader(text.TrimStart('﻿'));
		while (reader.Next() is { } row)
		{
			if (row.Fields is not [""])
				rows.Add(row);
		}

		return rows;
	}

	private sealed class Reader(string text)
	{
		private int _at;
		private int _line = 1;

		public CsvRow? Next()
		{
			if (_at >= text.Length)
				return null;

			var start = _line;
			var fields = new List<string>();
			while (true)
			{
				var (field, closed) = text[_at..].StartsWith('"') ? Quoted() : (Plain(), true);
				fields.Add(field);
				if (!closed)
					return new CsvRow(start, fields, Closed: false);

				if (_at < text.Length && text[_at] == ',')
				{
					_at++;
					continue;
				}

				EndLine();
				return new CsvRow(start, fields);
			}
		}

		private string Plain()
		{
			var end = text.IndexOfAny([',', '\n', '\r'], _at);
			end = end < 0 ? text.Length : end;
			var field = text[_at..end];
			_at = end;
			return field;
		}

		private (string Field, bool Closed) Quoted()
		{
			var field = new StringBuilder();
			_at++;
			while (_at < text.Length)
			{
				var c = text[_at++];
				if (c != '"')
				{
					_line += c == '\n' ? 1 : 0;
					field.Append(c);
				}
				else if (_at < text.Length && text[_at] == '"')
				{
					field.Append('"');
					_at++;
				}
				else
				{
					return (field.Append(Plain()).ToString(), true);
				}
			}

			return (field.ToString(), false);
		}

		private void EndLine()
		{
			if (_at < text.Length && text[_at] == '\r')
				_at++;
			if (_at < text.Length && text[_at] == '\n')
				_at++;

			_line++;
		}
	}
}
