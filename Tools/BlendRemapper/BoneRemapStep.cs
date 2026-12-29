using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.BlendRemapper;

public sealed class BoneRemapStep(string resource, BoneMap bones, VertexLayout layout) : IModStep
{
	public string Name => ToolIds.Blend;

	public void Apply(ModContext mod)
	{
		if (ManualBuffer.Find(mod, Name, resource) is not { } buffer)
			return;

		if (buffer.Resource.Stride is { } stride && stride != layout.Stride)
		{
			mod.Report.Warning(Name, ReportSubject.Of(buffer.Resource.Section), MessageCode.StrideMismatch, stride, layout.Stride);
			return;
		}

		mod.Report.Info(Name, ReportSubject.Of(buffer.Resource.Section), MessageCode.Bones, bones);
		ResourceConversion.Convert(mod, Name, buffer.Resource, layout, layout, [], bones.Remap());
	}
}
