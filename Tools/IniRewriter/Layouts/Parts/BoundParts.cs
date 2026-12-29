using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;

internal static class BoundParts
{
	public static List<IniSection> Listed(LayoutRun run, IEnumerable<IniSection> sections) =>
		sections.Where(s => IniNodes.TopLevel(s, "ib") is null && PartDrawSite.OfBinding(run.Mod, s) is not null).ToList();

	public static List<IniSection> Toggled(IEnumerable<IniSection> sections) =>
		sections.Where(s => IniNodes.TopLevel(s, "ib") is null && s.Walk().Where("ib").Any(e => !IniNodes.IsNull(e.Entry.ValueCode))).ToList();

	public static void Take(LayoutRun run, ComponentSections component, IniSection part, string? condition, bool drawn)
	{
		var lines = new List<IniNode>();

		if (drawn && !part.Walk().Where("drawindexed").Any())
			lines.Add(new IniEntry(KeyNames.DrawIndexed, "auto"));

		Insert(part, PartDrawSite.OfBinding(run.Mod, part)?.Via, condition, lines);

		foreach (var line in lines)
			run.Edited(component, part, MessageCode.Added, $"`{line}`");
	}

	private static void Insert(IniSection part, ScopedEntry? call, string? condition, List<IniNode> lines)
	{
		if (lines.Count == 0)
			return;

		if (condition is not null && !Holds(call, condition))
			IniNodes.AddToEnd(part.Body, [IniNodes.If(condition, lines)]);
		else if (call is null)
			IniNodes.AddToEnd(part.Body, lines);
		else
			call.Container.InsertRange(call.Container.IndexOf(call.Entry) + 1, lines);
	}

	private static bool Holds(ScopedEntry? call, string condition) =>
		call is { Scope: [{ Branch: { Kind: BranchKind.If } branch }] } && branch.Condition?.Trim() == condition.Trim();
}
