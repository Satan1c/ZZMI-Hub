using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.Inspector;

public sealed class DescribeStep(FixerIndex index) : IModStep
{
	public string Name => ToolIds.Info;

	public void Apply(ModContext mod)
	{
		var plan = ModPlan.Of(mod, index);
		if (plan.Components.Count == 0)
			ReportNotRecognised(mod);

		foreach (var (component, _) in plan.Components)
		{
			var owner = new ReportSubject(component.Match.Owner);
			mod.Report.Add(ReportLevel.Info, Name, component.Status(), owner);
			Work(component).ForEach(work => mod.Report.Add(ReportLevel.Info, Name, work, owner));
		}
	}

	private void ReportNotRecognised(ModContext mod)
	{
		if (UnknownMeshHashes.Of(mod, index).Count == 0)
			mod.Report.Info(Name, null, MessageCode.NoKnownHashes);
	}

	public static List<Message> Work(ComponentPlan plan)
	{
		var work = new List<Message>();
		if (plan.Match.IsLatest)
			return work;

		if (plan.IsSplit)
			work.Add(Message.Of(MessageCode.WillSplit, string.Join(", ", plan.Targets.Select(t => t.Name))));
		else if (plan.Single is { } target && !target.Name.Equals(plan.Match.Component, StringComparison.OrdinalIgnoreCase))
			work.Add(Message.Of(MessageCode.WillRename, target.Name));

		if (plan.Targets.Any(t => !t.Bones.IsIdentity))
			work.Add(Message.Of(MessageCode.BonePaletteChanged));
		if (TexcoordChanged(plan))
			work.Add(Message.Of(MessageCode.TexcoordLayoutChanged));

		return work.Count > 0 ? work : [Message.Of(MessageCode.HashesOnly)];
	}

	private static bool TexcoordChanged(ComponentPlan plan) =>
		plan.From?.Layouts is { } from &&
		plan.Targets.Select(t => t.Latest?.Layouts).OfType<LayoutSet>().FirstOrDefault() is { } to &&
		!from.Get(BufferRole.Texcoord).SameShape(to.Get(BufferRole.Texcoord));
}
