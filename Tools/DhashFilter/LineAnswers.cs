using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.DhashFilter.Calls;
using ZZMI_Hub.Tools.DhashFilter.Draws;
using ZZMI_Hub.Tools.DhashFilter.Textures;

namespace ZZMI_Hub.Tools.DhashFilter;

internal sealed record FilterTarget(DrawnPart Drawn, string Role, Original Original);

internal sealed partial class LineAnswers(ModContext mod, Graph graph, DrawnParts parts, Originals originals)
{
	[GeneratedRegex(@"^(?:(?:ref|reference|copy)\s+)?(?<name>\S.*)$", RegexOptions.IgnoreCase)]
	private static partial Regex ReferenceRegex();

	public Dictionary<IniEntry, Answer<FilterTarget>> Of(IEnumerable<ScopedEntry> lines, IReadOnlyList<Flow> flows)
	{
		var uses = flows.SelectMany(Of).ToLookup(use => use.Entry, use => use.Answer);

		return lines.ToDictionary(
			line => line.Entry,
			line => AnswerTo(line, uses[line.Entry]));
	}

	private Answer<FilterTarget> AnswerTo(ScopedEntry line, IEnumerable<Answer<FilterTarget>> uses)
	{
		if (TextureKeys.IsPostSlotLine(line.Entry))
			return Answer<FilterTarget>.Skip(MessageCode.FilterAfterDraw);

		return graph.HasKnownCallers(line.Section) ? Agreed(uses) : Answer<FilterTarget>.Skip(MessageCode.FilterCalledFromOutside);
	}

	private IEnumerable<(IniEntry Entry, Answer<FilterTarget> Answer)> Of(Flow flow)
	{
		for (var at = 0; at < flow.Steps.Count; at++)
		{
			if (TextureKeys.IsTextureLine(flow.Steps[at].Line.Entry))
				yield return (flow.Steps[at].Line.Entry, Of(flow, at));
		}

		if (!flow.IsCut)
			yield break;

		foreach (var line in flow.Reached)
			yield return (line.Entry, Answer<FilterTarget>.Skip(MessageCode.FilterRunUnknown));
	}

	private Answer<FilterTarget> Of(Flow flow, int at)
	{
		var line = flow.Steps[at].Line;

		if (flow.Root.Kind == IniSectionKind.CustomShader)
			return Answer<FilterTarget>.Skip(MessageCode.FilterInCustomShader);

		var part = parts.Find(flow.Root, line.Scope);
		if (part.Value is not { } drawn)
			return new Answer<FilterTarget>(null, part.Reason);

		var said = RoleOf(line);
		if (said.Value is not { } role)
			return new Answer<FilterTarget>(null, said.Reason);

		if (TextureKeys.IsSlotFixLine(line.Entry) && !flow.IsPlaced(at))
			return Answer<FilterTarget>.Skip(MessageCode.FilterNotPlaced);

		var original = originals.Of(drawn, role);

		if (original.Value is not { } found)
			return new Answer<FilterTarget>(null, original.Reason);

		return parts.OfTiedOwners(drawn, flow.Root, line.Scope).All(tied => HasOriginal(tied, role, found))
			? Answer<FilterTarget>.Of(new FilterTarget(drawn, role, found))
			: Answer<FilterTarget>.Skip(MessageCode.FilterOwnersDiffer);
	}

	private Answer<string> RoleOf(ScopedEntry line)
	{
		var holder = mod.OwnerOf(line.Section);

		if (!IsPlain(holder, line.Entry))
			return Answer<string>.Skip(MessageCode.FilterModifierUnknown);

		return TextureRoles.Of(holder, line.Entry) is { } role ? Answer<string>.Of(role) : Answer<string>.Skip(MessageCode.FilterRoleUnknown);
	}

	private static bool IsPlain(ModContext holder, IniEntry entry)
	{
		if (entry.Modifiers.Count > 0 || ReferenceRegex().Match(entry.ValueCode.Trim()) is not { Success: true } reference)
			return false;

		var name = reference.Groups["name"].Value;

		return !name.Any(char.IsWhiteSpace) || holder.NamespaceAnalysis.ResourceNamed(name) is not null;
	}

	private bool HasOriginal(Answer<DrawnPart> part, string role, Original original) =>
		part.Value is { } drawn && originals.Of(drawn, role).Value == original;

	private static Answer<FilterTarget> Agreed(IEnumerable<Answer<FilterTarget>> uses)
	{
		var answers = uses.DistinctBy(use => (use.Value?.Original, use.Reason)).ToList();

		return answers switch
		{
			[] => Answer<FilterTarget>.Skip(MessageCode.FilterNeverRun),
			[var only] => only,
			_ => Answer<FilterTarget>.Skip(MessageCode.FilterOriginalsDiffer),
		};
	}
}
