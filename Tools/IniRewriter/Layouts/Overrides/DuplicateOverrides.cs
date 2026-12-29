using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Overrides;

internal static class DuplicateOverrides
{
	private static readonly string[] Allowed = ["hash", "handling", "filter_index", "vb0", "vb1", "vb2", "draw"];

	public static void Remove(LayoutRun run)
	{
		foreach (var section in OldStyleOverrides.Unknown(run).ToList())
		{
			if (Original(run, section) is { } bound)
				Drop(run, section, bound);
		}
	}

	private static BoundBuffers? Original(LayoutRun run, IniSection section)
	{
		if (!IniNodes.OnlyHasKeys(section, Allowed))
			return null;

		var position = IniNodes.TopLevel(section, "vb0");
		var blend = IniNodes.TopLevel(section, "vb2");
		var draw = IniNodes.TopLevel(section, "draw");
		if (position is null || blend is null || draw is null)
			return null;

		var texcoord = IniNodes.TopLevel(section, "vb1");

		return run.Bound.FirstOrDefault(b => b.Matches(position, texcoord, blend, draw));
	}

	private static void Drop(LayoutRun run, IniSection section, BoundBuffers bound)
	{
		run.Remove(section);

		var owner = bound.Component.Name;
		if (bound.Converted)
			run.Edited(bound.Component, section, MessageCode.DuplicateOverrideRemoved, $"[{section.Name}]", owner);
		else
			run.Reported(section, MessageCode.DuplicateOverrideRemoved, $"[{section.Name}]", owner);
	}
}
