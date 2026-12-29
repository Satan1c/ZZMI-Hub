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

namespace ZZMI_Hub.Tools.TexcoordRemapper;

public sealed class TexcoordRemapStep(FixerIndex index, FixMode mode = FixMode.Convert) : IModStep
{
	public string Name => ToolIds.Texcoord;

	public void Apply(ModContext mod)
	{
		var modPlan = mod.Plan(index);
		var shown = modPlan.Components.Where(c => !HiddenMatches.IsHidden(mod, modPlan.Fingerprint, c.Plan.Match)).ToList();
		var pending = shown.SelectMany(c => Pending(mod, modPlan.Fingerprint, c.Plan, c.Resources)).ToList();

		SharedBufferWrite.KeepOthers(mod, Name, modPlan.Fingerprint, shown, BufferRole.Texcoord, pending.Select(work => (work.Plan, work.Resource)).ToHashSet());

		foreach (var work in pending)
			Remap(mod, work);
	}

	private sealed record Work(
		ComponentPlan Plan,
		BufferUser User,
		ResourceInfo Resource,
		VertexLayout Source,
		VertexLayout Target,
		IReadOnlyList<LayoutDeclaration> Declared,
		IReadOnlyList<ResourceBinding> Bindings);

	private List<Work> Pending(ModContext mod, ModFingerprint fingerprint, ComponentPlan plan, ComponentResources resources)
	{
		var target = plan.Targets.Select(t => t.Latest?.Layouts).OfType<LayoutSet>().FirstOrDefault()?.Get(BufferRole.Texcoord);
		if (target is null || target.Elements.Count == 0)
		{
			MissingLayouts.WarnWhenChanged(mod, Name, plan, resources, BufferRole.Texcoord, c => c.Texcoord, MessageCode.TexcoordLayoutMissing);
			return [];
		}

		var user = BufferUser.Of(fingerprint, plan.Match, resources);
		var pending = new List<Work>();
		foreach (var resource in resources.Of(BufferRole.Texcoord))
		{
			var declared = resources.DeclaredFor(BufferRole.Texcoord);
			var source = SourceLayouts.For(plan.Match, BufferRole.Texcoord, resource, declared);
			if (source is null)
			{
				mod.Report.Warning(Name, ReportSubject.Of(resource.Section), MessageCode.LayoutUnknown, resource.Stride, "Texcoord", plan.Match.Owner);
				continue;
			}

			if (!target.ReadAs([.. declared.Select(d => d.Change)], source.Stride).SameShape(source))
				pending.Add(new Work(plan, user, resource, source, target, declared, resources.BindingsOf(resource)));
		}

		return pending;
	}

	private void Remap(ModContext mod, Work work)
	{
		if (mode == FixMode.Declare)
			mod.Declare(Name, work.Resource, work.Source, work.Target, work.Bindings, work.Declared);
		else
			ResourceConversion.Convert(mod, Name, work.Resource, work.Source, work.Target, work.Declared, user: work.User);
	}
}
