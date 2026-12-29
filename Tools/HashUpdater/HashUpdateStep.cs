using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Buffers.Layouts;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Identification.Textures;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.HashUpdater;

public sealed class HashUpdateStep(FixerIndex index, bool slotfixFollows = false) : IModStep
{
	private readonly ComponentHashUpdate _hashes = new(ToolIds.Hash);
	private readonly SharedTextureOverrides _shared = new(new SharedTextures(index), ToolIds.Hash, slotfixFollows);

	public string Name => ToolIds.Hash;

	public void Apply(ModContext mod)
	{
		var plan = mod.Plan(index);
		var left = _hashes.WarnOfRanges(mod, plan).Concat(WarnOfBlends(mod, plan)).ToHashSet();

		foreach (var match in plan.Fingerprint.Overrides.Where(match => !left.Contains(match.Component)))
		{
			var component = plan.For(match.Component);
			if (component.IsSplit)
			{
				if (match.Ref.Kind == HashKind.Texture && HandledAsShared(mod, match, component))
					continue;

				if (!(slotfixFollows && match.Ref.Kind == HashKind.Texture))
					mod.Report.Detail(Name, ReportSubject.Of(match.Override.Section), MessageCode.LeftToSplitFixer, match.Component.Owner);
				continue;
			}

			if (component.Single?.Latest is not { } latest)
			{
				mod.Report.Warning(Name, ReportSubject.Of(match.Override.Section), MessageCode.NoLongerDrawn, match.Component.Owner);
				continue;
			}

			if (match.Ref.Kind == HashKind.Texture && _shared.Handle(mod, match, latest))
				continue;

			PartSplits.Apply(mod, index, Name, match, component, latest);
			_hashes.Update(mod, match, latest);
		}

		SharedHashPriority.Apply(mod, index, Name);
	}

	private List<ComponentMatch> WarnOfBlends(ModContext mod, ModPlan plan) =>
	[
		.. plan.Components
			.Where(c => c.Plan.Single?.Latest?.Layouts is { } layouts && layouts.Get(BufferRole.Blend).Elements.Count == 0)
			.Where(c => !HiddenMatches.IsHidden(mod, plan.Fingerprint, c.Plan.Match))
			.Where(c => MissingLayouts.WarnOfBlend(mod, Name, c.Plan, c.Resources))
			.Select(c => c.Plan.Match),
	];

	private bool HandledAsShared(ModContext mod, OverrideMatch match, ComponentPlan component) =>
		component.Targets.Select(target => target.Latest).Append(null).Any(latest => _shared.Handle(mod, match, latest));
}
