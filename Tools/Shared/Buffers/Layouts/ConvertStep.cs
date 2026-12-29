using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
namespace ZZMI_Hub.Tools.Shared.Buffers.Layouts;

public sealed class ConvertStep(string resource, VertexLayout from, VertexLayout to, FixMode mode = FixMode.Convert, string name = ToolIds.Layout) : IModStep
{
	public string Name => name;

	public void Apply(ModContext mod)
	{
		if (ManualBuffer.Find(mod, Name, resource) is not { } buffer)
			return;

		if (buffer.Resource.Stride is { } stride && stride != from.Stride)
		{
			mod.Report.Warning(Name, ReportSubject.Of(buffer.Resource.Section), MessageCode.StrideMismatch, stride, from.Stride);
			return;
		}

		if (from.SameShape(to))
		{
			mod.Report.Info(Name, ReportSubject.Of(buffer.Resource.Section), MessageCode.AlreadyInLayout);
			return;
		}

		if (mode == FixMode.Declare)
			mod.Declare(Name, buffer.Resource, from, to, buffer.Bindings, buffer.Declared);
		else
			ResourceConversion.Convert(mod, Name, buffer.Resource, from, to, buffer.Declared);
	}
}
