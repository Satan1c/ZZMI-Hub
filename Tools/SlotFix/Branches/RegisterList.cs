using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification.Textures;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.SlotFix.Branches;

internal sealed record RegisterList(IniEntry Call, IniSection List, ListedTexture? Texture)
{
	public static List<RegisterList> Of(SlotRun run, IniSection part, PartSnapshot fixer) =>
		[.. part.Body.OfType<IniEntry>()
			.Where(e => e.Is("run"))
			.Select(call => (Call: call, List: WritingList(run, part, call)))
			.Where(c => c.List is not null)
			.Select(c => new RegisterList(c.Call, c.List!, SlotOf(run, c.List!, fixer)))];

	private static IniSection? WritingList(SlotRun run, IniSection part, IniEntry call)
	{
		var reached = PartDrawSite.Reached(run.Mod, call, [part]);

		if (reached.FirstOrDefault() is not { } list || !run.Ini.Sections.Contains(list))
			return null;

		return reached.Any(l => l.Walk().Any(e => SlotTexture.IsRegister(e.Entry.Key))) ? list : null;
	}

	private static ListedTexture? SlotOf(SlotRun run, IniSection list, PartSnapshot fixer)
	{
		if (run.Swaps.OfRegister(list) is not { } swap || MainSlots.OfRegister(swap.Register) is not { } slot)
			return null;

		return fixer.Textures.Any(t => SlotTexture.SlotOf(t.Slot) == slot) ? ListedTexture.OfRegister(list, slot, swap.Tree) : null;
	}
}
