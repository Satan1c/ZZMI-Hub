using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.BlendRemapper;

public static class BlendRemapperExtensions
{
	public static IEnumerable<ModContext> RemapBlends(this IEnumerable<ModContext> mods, FixerIndex index, FixMode mode = FixMode.Convert, bool updateHashes = false) =>
		mods.Then(new BlendRemapStep(index, mode, updateHashes));

	public static IEnumerable<ModContext> RemapBones(this IEnumerable<ModContext> mods, string resource, BoneMap bones, VertexLayout layout) =>
		mods.Then(new BoneRemapStep(resource, bones, layout));
}
