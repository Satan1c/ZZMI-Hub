using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Overrides;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;

internal static class ListCallers
{
	public static void Follow(LayoutRun run, ComponentSections component, IniSection list)
	{
		var owners = component.Position.Concat(component.Blend).ToList();
		var lods = LodCallers(run, component, owners);
		var callers = owners.Concat(lods).Where(s => CommandLists.Reached(run, [s]).Contains(list)).ToList();

		foreach (var caller in callers)
			Unguard(run, caller, list);

		var blend = component.Blend.FirstOrDefault();

		foreach (var caller in callers.Where(component.Position.Contains))
		{
			if (blend is null)
				blend = VertexOverrides.Rename(run, component, caller);
			else
				VertexOverrides.Merge(run, caller, blend);
		}
	}

	public static void FollowCurrentLods(LayoutRun run, ComponentSections component, IniSection list)
	{
		var owners = component.Position.Concat(component.Blend).ToList();
		foreach (var caller in LodCallers(run, component, owners))
		{
			if (Unguard(run, caller, list))
				run.Edited(component, caller, MessageCode.LayoutConverted, component.Name, "Blend");
		}
	}

	private static IEnumerable<IniSection> LodCallers(LayoutRun run, ComponentSections component, List<IniSection> owners) =>
		run.Ini.Sections.Where(s => !owners.Contains(s) && CommandLists.IsLodOverride(run, s, component, owners));

	private static bool Unguard(LayoutRun run, IniSection caller, IniSection list)
	{
		var calls = caller.Walk().Where("run").Where(e => run.Mod.ResolveSection(e.Entry.ValueCode)?.Section == list).ToList();
		var lifted = false;

		foreach (var call in calls)
			lifted |= Lift(caller, call);

		return lifted;
	}

	private static bool Lift(IniSection caller, ScopedEntry call)
	{
		var guards = call.Scope.Reverse().TakeWhile(s => DrawSite.IsGuard(s.Branch) && s.Block.Branches.Count == 1).Count();
		if (guards == 0)
			return false;

		var depth = call.Scope.Count - guards;
		var outer = depth == 0 ? caller.Body : call.Scope[depth - 1].Branch.Body;

		outer.Insert(outer.IndexOf(call.Scope[depth].Block), IniNodes.Fresh(call.Entry));
		call.RemoveWithEmptyBlocks();
		return true;
	}
}
