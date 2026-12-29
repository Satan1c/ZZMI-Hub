using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Buffers.Layouts;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.BlendRemapper;

public sealed class BlendRemapStep(FixerIndex index, FixMode mode = FixMode.Convert, bool updateHashes = false) : IModStep
{
	private readonly ComponentHashUpdate _hashes = new(ToolIds.Blend);

	public string Name => ToolIds.Blend;

	public void Apply(ModContext mod)
	{
		var modPlan = mod.Plan(index);
		var changes = modPlan.Components.Select(c => ChangeFor(mod, modPlan.Fingerprint, c.Plan, c.Resources)).OfType<Change>().ToList();

		KeepUnchanged(mod, modPlan, changes);

		foreach (var change in changes)
			Apply(mod, change);
	}

	private Change? ChangeFor(ModContext mod, ModFingerprint fingerprint, ComponentPlan plan, ComponentResources resources)
	{
		if (plan.Single is not { Latest.Layouts: { } layouts } target)
			return null;

		var layout = layouts.Get(BufferRole.Blend);
		if (layout.Elements.Count == 0)
		{
			MissingLayouts.WarnOfBlend(mod, Name, plan, resources);
			return null;
		}

		var pending = Pending(mod, plan, resources, layout, target);
		if (pending.Count == 0)
			return null;

		var overrides = fingerprint.For(plan.Match).ToList();
		if (updateHashes && !(CanRehash(mod, plan, overrides, target) && AllReadable(mod, pending)))
			return null;

		return new Change(plan, resources, target, overrides, BufferUser.Of(fingerprint, plan.Match, resources), pending);
	}

	private void KeepUnchanged(ModContext mod, ModPlan modPlan, List<Change> changes)
	{
		var shown = modPlan.Components.Where(c => !HiddenMatches.IsHidden(mod, modPlan.Fingerprint, c.Plan.Match)).ToList();
		var converted = changes
			.SelectMany(change => change.Pending.Where(work => !IsDeclared(change)).Select(work => (change.Plan, work.Resource)))
			.ToHashSet();

		SharedBufferWrite.KeepOthers(mod, Name, modPlan.Fingerprint, shown, BufferRole.Blend, converted);
	}

	private void Apply(ModContext mod, Change change)
	{
		var remapped = change.Pending.Select(work => Remap(mod, change, work)).ToList().All(done => done);
		if (updateHashes && remapped)
			change.Overrides.ForEach(o => _hashes.Update(mod, o, change.Target.Latest!));
	}

	private sealed record Change(ComponentPlan Plan, ComponentResources Resources, PlanTarget Target, List<OverrideMatch> Overrides, BufferUser User, List<Work> Pending);

	private bool IsDeclared(Change change) => mode == FixMode.Declare && change.Target.Bones.IsIdentity;

	private bool CanRehash(ModContext mod, ComponentPlan plan, List<OverrideMatch> overrides, PlanTarget target)
	{
		if (overrides.All(o => ComponentHashUpdate.CanUpdate(o, target.Latest!)))
			return true;

		mod.Report.Warning(Name, new ReportSubject(plan.Match.Owner), MessageCode.BlendNeedsFix);
		return false;
	}

	private bool AllReadable(ModContext mod, List<Work> pending)
	{
		var checks = pending.Select(work => ResourceConversion.CheckReadable(mod, Name, work.Resource, work.Source)).ToList();

		return checks.All(readable => readable);
	}

	private sealed record Work(ResourceInfo Resource, VertexLayout Source, VertexLayout Target, IReadOnlyList<LayoutDeclaration> Declared);

	private List<Work> Pending(ModContext mod, ComponentPlan plan, ComponentResources resources, VertexLayout targetLayout, PlanTarget target)
	{
		var pending = new List<Work>();
		foreach (var resource in resources.Of(BufferRole.Blend))
		{
			var declared = resources.DeclaredFor(BufferRole.Blend);
			var source = SourceLayouts.For(plan.Match, BufferRole.Blend, resource, declared);
			if (source is null)
			{
				mod.Report.Warning(Name, ReportSubject.Of(resource.Section), MessageCode.LayoutUnknown, resource.Stride, "Blend", plan.Match.Owner);
				continue;
			}

			var reads = targetLayout.ReadAs([.. declared.Select(d => d.Change)], source.Stride);
			if (reads.SameShape(source) && LeavesUnchanged(mod, resource, source, target.Bones))
				continue;

			pending.Add(new Work(resource, source, targetLayout, declared));
		}

		return pending;
	}

	private bool Remap(ModContext mod, Change change, Work work)
	{
		var owner = new ReportSubject(change.Plan.Match.Owner);
		var bones = change.Target.Bones;

		if (bones.IsIdentity)
			mod.Report.Info(Name, owner, MessageCode.BonesUnchanged);
		else
			mod.Report.Info(Name, owner, MessageCode.Bones, bones);

		if (IsDeclared(change))
		{
			mod.Declare(Name, work.Resource, work.Source, work.Target, change.Resources.BindingsOf(work.Resource), work.Declared);
			return true;
		}

		return ResourceConversion.Convert(mod, Name, work.Resource, work.Source, work.Target, work.Declared, bones.Remap(), change.User);
	}

	private static bool LeavesUnchanged(ModContext mod, ResourceInfo resource, VertexLayout layout, BoneMap bones) =>
		bones.IsIdentity || ResourceConversion.ReadWhole(mod, resource, layout) is { } data && bones.LeavesUnchanged(data, layout);
}
