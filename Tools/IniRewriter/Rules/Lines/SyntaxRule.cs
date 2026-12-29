using System.Collections.Frozen;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Lines;

public sealed class SyntaxRule : IIniRule
{
	private const string Marker = "disabled by ZZMI-Hub";

	private static readonly Dictionary<MessageCode, Message> FixedOnWrite = new()
	{
		[MessageCode.MissingEndif] = Message.Of(MessageCode.AddedMissing, "`endif`"),
		[MessageCode.FlowSpelling] = Message.Of(MessageCode.FlowRespelled),
	};
	private static readonly FrozenSet<MessageCode> FixedHere = new HashSet<MessageCode>(
	[
		MessageCode.StrayFlow, MessageCode.OutsideSection, MessageCode.MalformedLine, MessageCode.EmptyValue, MessageCode.InlineComment,
		MessageCode.HeaderSuffix, MessageCode.HeaderUnclosed,
	]).ToFrozenSet(EqualityComparer<MessageCode>.Default);

	private readonly record struct Repaired(ReportSubject About, Message Message);

	public void Apply(ModContext mod, string step, bool fix)
	{
		foreach (var diagnostic in mod.Ini.Diagnostics)
		{
			if (fix && FixedOnWrite.TryGetValue(diagnostic.Code, out var repair))
				mod.IniEdited(step, About(diagnostic), repair);
			else if (!fix || !FixedHere.Contains(diagnostic.Code))
				Report(mod, step, diagnostic);
		}

		if (!fix)
			return;

		foreach (var repair in CloseHeaders(mod.Ini).Concat(MoveHeaderSuffixes(mod.Ini)).Concat(RepairLines(mod.Ini)).ToList())
			mod.IniEdited(step, repair.About, repair.Message);
	}

	private static void Report(ModContext mod, string step, IniDiagnostic diagnostic)
	{
		var level = diagnostic.Severity == DiagnosticSeverity.Error ? ReportLevel.Error : ReportLevel.Warning;
		mod.Report.Add(level, step, diagnostic.Message, About(diagnostic));
	}

	private static ReportSubject? About(IniDiagnostic diagnostic) =>
		diagnostic.Section is not null || diagnostic.Line > 0 ? new ReportSubject(diagnostic.Section ?? "", diagnostic.Line) : null;

	private static IEnumerable<Repaired> CloseHeaders(IniDocument ini)
	{
		foreach (var section in ini.Sections.Where(s => s.Source is { } source && !source.Text.Contains(']')))
		{
			section.Source!.Touch();
			yield return new Repaired(ReportSubject.Of(section), Message.Of(MessageCode.AddedMissing, "`]`"));
		}
	}

	private static IEnumerable<Repaired> MoveHeaderSuffixes(IniDocument ini)
	{
		foreach (var section in ini.Sections.Where(s => s.HeaderSuffix.Trim().Length > 0))
		{
			var suffix = section.HeaderSuffix.Trim();
			section.HeaderSuffix = "";
			if (!suffix.StartsWith(';'))
			{
				yield return new Repaired(ReportSubject.Of(section), Message.Of(MessageCode.HeaderSuffixRemoved, suffix));
				continue;
			}

			section.LeadingComments.Add(new IniComment(suffix[1..]) { Line = section.Line });
			yield return new Repaired(ReportSubject.Of(section), Message.Of(MessageCode.HeaderCommentMoved));
		}
	}

	private static IEnumerable<Repaired> RepairLines(IniDocument ini)
	{
		var bodies = new[] { (Nodes: ini.Preamble, Section: (IniSection?)null) }
			.Concat(ini.Sections.SelectMany(s => Lists(s.Body).Select(list => (Nodes: list, Section: (IniSection?)s))));

		foreach (var (nodes, section) in bodies.ToList())
		{
			foreach (var node in nodes.ToList())
			{
				foreach (var repair in RepairsOf(nodes, node, section))
					yield return new Repaired(new ReportSubject(section?.Name ?? "", node.Line), repair);
			}
		}
	}

	private static IEnumerable<Message> RepairsOf(List<IniNode> nodes, IniNode node, IniSection? section)
	{
		if (Repair(nodes, node, section) is not { } first)
			yield break;

		yield return first;

		if (nodes.Contains(node) && Repair(nodes, node, section) is { } second)
			yield return second;
	}

	private static Message? Repair(List<IniNode> nodes, IniNode node, IniSection? section) => node switch
	{
		IniRawLine raw => Disable(nodes, raw, raw.Text),
		IniEntry entry when IsIgnored(entry, section) => Disable(nodes, entry, entry.ToString()),
		IniEntry { InlineCommentStart: >= 0 } entry => SplitInlineComment(nodes, entry),
		_ => null,
	};

	private static bool IsIgnored(IniEntry entry, IniSection? section) => section is null
		? !entry.Is("namespace") && !entry.Is("condition")
		: entry.Value is "" || (entry.Value is null && !section.Kind.IsCommandList());

	private static Message SplitInlineComment(List<IniNode> nodes, IniEntry entry)
	{
		var at = entry.InlineCommentStart;
		var comment = entry.Value![(at + 1)..];
		entry.Value = entry.Value[..at].TrimEnd();
		var note = new IniComment(comment) { Line = entry.Line, Source = entry.Source?.Rewritten() };
		nodes.Insert(nodes.IndexOf(entry), note);
		return Message.Of(MessageCode.InlineCommentMoved, entry.Key);
	}

	private static Message Disable(List<IniNode> nodes, IniNode node, string text)
	{
		var disabled = new IniComment($" {text} ; {Marker}") { Line = node.Line, Source = node.Source?.Rewritten() };
		nodes[nodes.IndexOf(node)] = disabled;
		return Message.Of(MessageCode.IgnoredLineDisabled, text);
	}

	private static IEnumerable<List<IniNode>> Lists(List<IniNode> nodes) =>
		nodes.OfType<IniConditional>().SelectMany(b => b.Branches).SelectMany(b => Lists(b.Body)).Prepend(nodes);
}
