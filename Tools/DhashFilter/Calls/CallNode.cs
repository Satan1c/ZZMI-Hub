using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.DhashFilter.Calls;

internal sealed record CallNode(ModContext Holder, IniSection Section);

internal readonly record struct CallTarget(CallNode? Node, bool IsUnknown)
{
	public static readonly CallTarget BuiltIn = new(null, IsUnknown: false);
	public static readonly CallTarget Unknown = new(null, IsUnknown: true);

	public static CallTarget Of(CallNode node) => new(node, IsUnknown: false);
}
