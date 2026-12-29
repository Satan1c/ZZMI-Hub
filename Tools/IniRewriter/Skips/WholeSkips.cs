using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.IniRewriter.Skips;

internal sealed class WholeSkips(ModContext mod, string step, FixerIndex? index, SkipRemoval removal, HeldSections held)
{
	public bool TryMove(SkipComponent component)
	{
		if (component is not { Blend: { } hash, Blends: [var blend] } || !component.Ib.Any(SkipComponent.Draws))
			return false;

		var skips = component.Ib.SelectMany(info => info.Entries).Where(line => ComponentBlend.IsSkip(line.Entry)).ToList();
		if (!component.HidesEveryPart() || !SkipConditions.TryShared(skips, out var condition))
			return false;

		if (!StaysTheSame(component, hash, blend, skips, condition) || BlendSkips.Add(mod, [blend], condition) is null)
			return false;

		mod.IniEdited(step, ReportSubject.Of(blend), MessageCode.Added, "`handling = skip`");
		removal.Remove(Movable(skips));

		return true;
	}

	private bool StaysTheSame(SkipComponent component, string hash, IniSection blend, List<ScopedEntry> skips, string? condition) =>
		BlendCoverage.DrawsVertices(mod, blend, condition)
		&& SkipConditions.HoldEarlier(mod, skips)
		&& component.Ib.All(info => index is null || SharedBuffers.MeanTheSame(index, info.Hash!, hash));

	private List<ScopedEntry> Movable(List<ScopedEntry> skips) =>
		[.. skips.Where(line => line.Section.Kind == IniSectionKind.TextureOverride && !(SkipOnlySections.OnlyHides(line.Section) && held.Holds(line.Section)))];
}
