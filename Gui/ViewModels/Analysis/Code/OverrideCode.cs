using System.Globalization;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Gui.ViewModels.Analysis.Variables;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Analysis.Code;

public static class OverrideCode
{
	private const string Indent = "\t";
	private static readonly Dictionary<string, VariableViewModel> NoVariables = [];

	private sealed record Member(int Number, IReadOnlyList<string> Conditions, string? From, Func<string, CodeLine> Line)
	{
		public bool IsGrouped => Conditions.Count > 0 || From is not null;

		public bool SameGroup(Member? other) => other is not null && From == other.From && Conditions.SequenceEqual(other.Conditions);
	}

	public static ILookup<int, ApiDiagnostic> ByLine(IEnumerable<ApiDiagnostic> diagnostics) =>
		diagnostics
			.SelectMany(d => Collapse.Lines([], d.Lines, d.Line).Select(l => (l, d)))
			.OrderByDescending(t => t.d.Severity)
			.ToLookup(t => t.l, t => t.d);

	public static IReadOnlyList<CodeLine> Lines(
		ApiOverride item, ILookup<int, ApiDiagnostic> diagnostics, IReadOnlyDictionary<string, string> missing,
		IReadOnlyDictionary<string, VariableViewModel>? variables = null) =>
		[.. Body(item, missing, variables ?? NoVariables)
			.Select(line => line with { Notes = WorstFirst(line.Notes, NotesOn(line.Number, diagnostics)) })];

	private static IEnumerable<CodeLine> Body(
		ApiOverride item, IReadOnlyDictionary<string, string> missing, IReadOnlyDictionary<string, VariableViewModel> variables)
	{
		yield return Header(item);

		foreach (var setting in item.Settings)
			yield return Setting(setting);

		var members = item.Bindings.Select(b => Binding(b, item.Section, missing))
			.Concat(item.Draws.Select(d => Draw(d, item.Section)))
			.OrderBy(member => member.Number);

		foreach (var line in Grouped(members, variables))
			yield return line;
	}

	private static CodeLine Header(ApiOverride item) =>
		new(item.Line, [
			new("[", Role.Section),
			.. Names.Of(item.Section, Role.Section),
			new("]", Role.Section),
		]);

	private static CodeLine Setting(ApiSetting setting)
	{
		var isNumber = setting.Key.Equals("hash", StringComparison.OrdinalIgnoreCase)
			|| double.TryParse(setting.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
		var value = new CodeSpan(setting.Value, isNumber ? Role.Number : Role.Value);

		return new CodeLine(setting.Line, Assignment(Indent, setting.Key, [value]));
	}

	private static Member Binding(ApiBinding binding, string owner, IReadOnlyDictionary<string, string> missing) => new(
		binding.Line,
		binding.Conditions,
		binding.Section != owner ? binding.Section : null,
		indent => new CodeLine(binding.Line, Assignment(indent, binding.Slot, [.. Names.Of(binding.Resource, Role.Reference)]))
		{
			Notes = MissingNote(binding, missing),
		});

	private static List<Note> MissingNote(ApiBinding binding, IReadOnlyDictionary<string, string> missing) =>
		missing.TryGetValue(binding.Resource, out var file)
			? [new Note(Words.Of(Message.Of(MessageCode.PathMissing, file)), DiagnosticSeverity.Error)]
			: [];

	private static Member Draw(ApiDraw draw, string owner) => new(
		draw.Line,
		draw.Conditions,
		draw.Section != owner ? draw.Section : null,
		indent => new CodeLine(draw.Line, [.. Assignment(indent, DrawKey(draw), DrawValue(draw)), .. ObjectName(draw)]));

	private static string DrawKey(ApiDraw draw) => draw.Kind == DrawKind.Vertices ? KeyNames.Draw : KeyNames.DrawIndexed;

	private static CodeSpan[] DrawValue(ApiDraw draw) => draw.Kind switch
	{
		DrawKind.IndexedAuto => [new("auto", Role.Value)],
		DrawKind.Indexed => Numbers(draw.Count, draw.Start, draw.BaseVertex),
		_ => Numbers(draw.Count, draw.Start),
	};

	private static CodeSpan[] ObjectName(ApiDraw draw) =>
		draw.Object is { } name ? [new("  ", Role.Plain), new("; ", Role.Comment), new(name, Role.Comment)] : [];

	private static IEnumerable<CodeLine> Grouped(
		IEnumerable<Member> members, IReadOnlyDictionary<string, VariableViewModel> variables)
	{
		Member? previous = null;
		foreach (var member in members)
		{
			if (member.IsGrouped && !member.SameGroup(previous))
				yield return GroupHeader(member, variables);

			previous = member;
			yield return member.Line(member.IsGrouped ? Indent + Indent : Indent);
		}
	}

	private static CodeLine GroupHeader(Member member, IReadOnlyDictionary<string, VariableViewModel> variables)
	{
		List<IEnumerable<CodeSpan>> parts = [];
		if (member.Conditions.Count > 0)
			parts.Add(Commented($"when {string.Join(" and ", member.Conditions)}", variables));

		if (member.From is { } list)
			parts.Add([new("from ", Role.Comment), .. Names.Of(list, Role.Comment)]);

		var joined = parts.SelectMany((part, i) => i == 0 ? part : [new CodeSpan(" · ", Role.Comment), .. part]);
		return new CodeLine(0, [new(Indent, Role.Plain), new("; ", Role.Comment), .. joined]);
	}

	private static CodeSpan[] Numbers(params int[] numbers) =>
		[.. numbers.SelectMany((number, i) => i == 0
			? [new CodeSpan(number.ToString(), Role.Number)]
			: new CodeSpan[] { new(", ", Role.Plain), new(number.ToString(), Role.Number) })];

	private static CodeSpan[] Assignment(string indent, string key, CodeSpan[] value) =>
		[new(indent, Role.Plain), new(key, Role.Key), new(" = ", Role.Plain), .. value];

	private static IEnumerable<CodeSpan> Commented(string text, IReadOnlyDictionary<string, VariableViewModel> variables)
	{
		var at = 0;
		foreach (var range in IniVariables.Ranges(text))
		{
			if (range.Start.Value > at)
				yield return new CodeSpan(text[at..range.Start], Role.Comment);

			var name = text[range];
			var tip = variables.TryGetValue(name, out var variable) ? () => variable.Tip : (Func<string>?)null;
			yield return new CodeSpan(name, Role.Variable, tip);
			at = range.End.Value;
		}

		if (at < text.Length)
			yield return new CodeSpan(text[at..], Role.Comment);
	}

	private static List<Note> WorstFirst(IEnumerable<Note> own, List<Note> reported) =>
		[.. own.ExceptBy(reported.Select(note => note.Text), note => note.Text).Concat(reported).OrderByDescending(note => note.Severity)];

	private static List<Note> NotesOn(int line, ILookup<int, ApiDiagnostic> diagnostics) =>
		[.. diagnostics[line].Select(d => new Note(MessageSpans.Plain(Words.Of(d.Message)), d.Severity))];
}
