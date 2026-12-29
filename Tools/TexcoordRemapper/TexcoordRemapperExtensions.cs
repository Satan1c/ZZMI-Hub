using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Buffers;

namespace ZZMI_Hub.Tools.TexcoordRemapper;

public static class TexcoordRemapperExtensions
{
	public static IEnumerable<ModContext> RemapTexcoords(this IEnumerable<ModContext> mods, FixerIndex index, FixMode mode = FixMode.Convert) =>
		mods.Then(new TexcoordRemapStep(index, mode));
}
