using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini.Renames;

namespace ZZMI_Hub.Tools.Shared.Ini.Unused;

public static class UnusedResources
{
	public static bool Sweep(ModContext mod, string step, NameReferences references, List<IniSection> commentedOut)
	{
		if (mod.Ini.Namespace is not null)
			return false;

		var swept = false;

		foreach (var resource in mod.Ini.OfKind(IniSectionKind.Resource).Except(commentedOut).ToList())
		{
			if (references.Live(resource))
				continue;

			if (!references.InComments(resource))
			{
				SectionRemoval.RemoveUnused(mod.Ini, resource);
				mod.IniEdited(step, ReportSubject.Of(resource), MessageCode.UnusedResourceRemoved);
				swept = true;
			}
			else if (CommentedSections.CanComment(resource))
			{
				commentedOut.Add(resource);
				mod.IniEdited(step, ReportSubject.Of(resource), MessageCode.ResourceCommentedOut);
				swept = true;
			}
		}

		return swept;
	}
}
