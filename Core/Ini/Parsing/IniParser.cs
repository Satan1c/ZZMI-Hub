using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using static ZZMI_Hub.Core.Ini.Parsing.LineSyntax;

namespace ZZMI_Hub.Core.Ini.Parsing;

internal sealed class IniParser
{
	private readonly IniDocument _document;
	private readonly Stack<IniConditional> _open = new();
	private IniSection? _section;

	private IniParser(IniDocument document) => _document = document;

	public static IniDocument Parse(string text, string? path)
	{
		if (path is not null)
			IniEvents.Log.Parsed(path);

		var document = new IniDocument { Path = path, NewLine = DetectNewLine(text) };
		var parser = new IniParser(document);

		var lines = text.Split('\n');
		document.EndsWithNewLine = lines[^1].Length == 0;

		// Only a \r before a \n belongs to a line break, so a \r at the very end of the file is kept.
		var number = 0;
		foreach (var raw in lines.Take(document.EndsWithNewLine ? lines.Length - 1 : lines.Length))
			parser.Accept(number == lines.Length - 1 ? raw : raw.TrimEnd('\r'), ++number);

		parser.CloseOpenBlocks(number);
		parser.ExtractEpilogue();
		DuplicateKeys.Check(document);
		return document;
	}

	private List<IniNode> Target =>
		_open.Count > 0 ? _open.Peek().Branches[^1].Body : _section?.Body ?? _document.Preamble;

	private bool InCommandList => _section?.Kind.IsCommandList() == true;

	private void Accept(string raw, int number)
	{
		var line = raw.Trim();
		var source = new SourceLine(raw);

		if (line.Length == 0)
		{
			Target.Add(new IniBlank { Line = number, Source = source });
			return;
		}

		if (line[0] == ';')
		{
			Target.Add(new IniComment(line[1..]) { Line = number, Source = source });
			return;
		}

		if (TryHeader(line, out var name, out var suffix, out var closed))
		{
			OpenSection(name, suffix, closed, number, source);
			return;
		}

		var flow = Flow(line);
		if (flow.Keyword == FlowKeyword.None)
			AcceptEntry(Entry(line, number, source));
		else
			AcceptFlow(flow, line, number, flow.ExactSpelling && flow.Comment is null ? source : source.Rewritten());
	}

	private void OpenSection(string name, string suffix, bool closed, int number, SourceLine source)
	{
		var leading = TakeTrailingComments(Target);
		CloseOpenBlocks(number);

		var section = new IniSection(name)
		{
			Line = number,
			HeaderSuffix = suffix,
			Source = source,
		};
		section.LeadingComments.AddRange(leading);
		_section = section;

		if (!closed)
			Report(DiagnosticSeverity.Warning, number, MessageCode.HeaderUnclosed);
		else if (suffix.Trim().Length > 0)
			Report(DiagnosticSeverity.Warning, number, MessageCode.HeaderSuffix, suffix.Trim());

		if (section.Kind == IniSectionKind.Other)
			Report(DiagnosticSeverity.Warning, number, MessageCode.UnknownSection);

		if (section.Kind.IsPrefixed() && _document.Sections.Any(s => s.Is(name)))
			Report(DiagnosticSeverity.Warning, number, MessageCode.DuplicateSection);

		_document.Sections.Add(section);
	}

	private void AcceptEntry(IniEntry entry)
	{
		Target.Add(entry);

		if (_section is null)
		{
			if (!entry.Is("namespace") && !entry.Is("condition"))
				Report(DiagnosticSeverity.Warning, entry.Line, MessageCode.OutsideSection, entry);
		}
		else if (entry.Value is null && !InCommandList)
			Report(DiagnosticSeverity.Warning, entry.Line, MessageCode.MalformedLine, entry);

		if (entry.Value is "" && _section is not null)
			Report(DiagnosticSeverity.Warning, entry.Line, MessageCode.EmptyValue, entry.Key);
		else if (entry.InlineCommentStart >= 0)
			Report(DiagnosticSeverity.Warning, entry.Line, MessageCode.InlineComment, entry);
	}

	private void AcceptFlow(FlowLine flow, string line, int number, SourceLine source)
	{
		if (!InCommandList)
			Report(DiagnosticSeverity.Error, number, MessageCode.FlowOutsideCommandList, line);
		else if (!flow.ExactSpelling)
			Report(DiagnosticSeverity.Warning, number, MessageCode.FlowSpelling, line);

		if (flow.Keyword == FlowKeyword.If)
		{
			if (_open.Count == IniDocument.MaxNesting)
				throw new MessageException(MessageCode.NestingTooDeep, number, IniDocument.MaxNesting);

			var block = new IniConditional { Line = number };
			block.Branches.Add(new IniBranch(BranchKind.If, flow.Condition) { Line = number, Source = source });
			Target.Add(block);
			_open.Push(block);
			AddComment(flow, number);
			return;
		}

		if (_open.Count == 0)
		{
			Report(DiagnosticSeverity.Error, number, MessageCode.StrayFlow, line);
			Target.Add(new IniRawLine(line) { Line = number, Source = source });
			return;
		}

		CloseOrBranch(_open.Peek(), flow, line, number, source);
	}

	private void CloseOrBranch(IniConditional current, FlowLine flow, string line, int number, SourceLine source)
	{
		if (flow.Keyword == FlowKeyword.EndIf)
		{
			_open.Pop().EndSource = source;
			AddComment(flow, number);
			return;
		}

		if (current.Else is not null)
			Report(DiagnosticSeverity.Error, number, MessageCode.BranchAfterElse, line);

		current.Branches.Add(flow.Keyword == FlowKeyword.Else
			? new IniBranch(BranchKind.Else, null) { Line = number, Source = source }
			: new IniBranch(BranchKind.ElseIf, flow.Condition) { Line = number, Source = source });
		AddComment(flow, number);
	}

	private void AddComment(FlowLine flow, int number)
	{
		if (flow.Comment is not null)
			Target.Add(new IniComment(flow.Comment) { Line = number });
	}

	private void CloseOpenBlocks(int number)
	{
		while (_open.Count > 0)
		{
			var block = _open.Pop();
			Report(DiagnosticSeverity.Error, number, MessageCode.MissingEndif, block.Line);
			HoistTrailingBlanks(block);
		}
	}

	private void HoistTrailingBlanks(IniConditional block)
	{
		var body = block.Branches[^1].Body;
		var start = body.FindLastIndex(n => n is not IniBlank) + 1;

		Target.AddRange(body.Skip(start));
		body.RemoveRange(start, body.Count - start);
	}

	private static List<IniComment> TakeTrailingComments(List<IniNode> body)
	{
		var start = body.Count;
		while (start > 0 && body[start - 1] is IniComment)
			start--;

		var taken = body.Skip(start).Cast<IniComment>().ToList();
		body.RemoveRange(start, body.Count - start);
		return taken;
	}

	private void ExtractEpilogue()
	{
		var body = _document.Sections.Count > 0 ? _document.Sections[^1].Body : null;
		if (body is null)
			return;

		var start = body.Count;
		while (start > 0 && body[start - 1] is IniComment or IniBlank)
			start--;

		var separated = start < body.Count && body[start] is IniBlank;
		if (!separated)
			return;

		_document.Epilogue.AddRange(body.Skip(start));
		body.RemoveRange(start, body.Count - start);
	}

	private void Report(DiagnosticSeverity severity, int line, MessageCode code, params object?[] args) =>
		_document.Diagnostics.Add(new IniDiagnostic(severity, Message.Of(code, args), line, _section?.Name));

	private static string DetectNewLine(string text) => text.Contains("\r\n") ? "\r\n" : "\n";
}
