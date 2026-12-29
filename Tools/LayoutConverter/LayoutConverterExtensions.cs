using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Buffers.Layouts;

namespace ZZMI_Hub.Tools.LayoutConverter;

public static class LayoutConverterExtensions
{
	public static IEnumerable<ModContext> ConvertLayout(this IEnumerable<ModContext> mods, string resource, VertexLayout from, VertexLayout to, FixMode mode = FixMode.Convert) =>
		mods.Then(new ConvertStep(resource, from, to, mode));
}
