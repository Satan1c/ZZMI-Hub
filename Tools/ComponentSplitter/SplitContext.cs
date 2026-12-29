using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.ComponentSplitter.Routing;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.ComponentSplitter;

internal sealed record SplitContext(
	ModContext Mod,
	string Step,
	ComponentPlan Plan,
	IReadOnlyList<OverrideMatch> Overrides,
	IReadOnlyList<ModSkins> Skins,
	IndexRoutes Routes,
	BufferUser User)
{
	public string OldName => Plan.Match.Component;
}
