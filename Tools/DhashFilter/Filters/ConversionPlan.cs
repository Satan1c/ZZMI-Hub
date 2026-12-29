using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.DhashFilter.Calls;
using ZZMI_Hub.Tools.DhashFilter.Draws;
using ZZMI_Hub.Tools.DhashFilter.Textures;

namespace ZZMI_Hub.Tools.DhashFilter.Filters;

internal readonly record struct PlannedLine(ScopedEntry Line, Answer<FilterTarget> Answer);

internal sealed record ConversionPlan(IReadOnlyList<PlannedLine> Lines, IReadOnlyList<ScopedEntry> FinishedRuns, IReadOnlyList<MissingRuns> MissingRuns)
{
	public IEnumerable<PlannedLine> Converted => Lines.Where(line => line.Answer.Value is not null);

	public static ConversionPlan Of(ModContext mod, FixerIndex index)
	{
		var group = mod.NamespaceGroup;
		var graph = new Graph(mod);
		var flows = Flow.Of(graph, group);

		var lines = TextureLinesOf(group);
		var answers = new LineAnswers(mod, graph, DrawnParts.Of(group, index), new Originals(index)).Of(lines, flows);

		var mates = new Mates(graph, new SharedDraws(index), flows);
		var unrestored = new UnrestoredTextures(group, mates, index);
		var readOnly = ReadOnlyIn(group);
		var whole = Decide([]);
		var decision = readOnly.Count == 0 ? whole : Decide(readOnly);

		return new ConversionPlan(
			[.. lines.Select(line => new PlannedLine(line, AnswerTo(line.Entry, decision, whole)))],
			[.. decision.FinishedRuns],
			[.. decision.MissingRuns]);

		Decision Decide(HashSet<IniSection> held) => new(graph, flows, mates, unrestored, answers, held, mod.Workspace.IsSingleIni);
	}

	private static HashSet<IniSection> ReadOnlyIn(IEnumerable<ModContext> group) =>
		[.. group.Where(member => !member.IsWritten).SelectMany(member => member.Ini.Sections)];

	private static Answer<FilterTarget> AnswerTo(IniEntry line, Decision decision, Decision whole)
	{
		if (decision.AnswerTo(line) is { Value: not null } answer)
			return answer;

		return whole.AnswerTo(line) is { Value: null } kept ? kept : Answer<FilterTarget>.Skip(MessageCode.FilterRestNotChosen);
	}

	private static List<ScopedEntry> TextureLinesOf(IEnumerable<ModContext> group) =>
	[
		.. group
			.SelectMany(member => member.Ini.Sections)
			.Where(section => section.Kind.IsCommandList())
			.SelectMany(section => section.Walk())
			.Where(line => TextureKeys.IsTextureLine(line.Entry) || TextureKeys.IsPostSlotLine(line.Entry)),
	];
}
