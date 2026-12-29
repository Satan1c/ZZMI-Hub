using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.Ttl;

internal static class TtlCalls
{
	public static List<ScopedEntry> To(IniDocument ini, IniSection shader) =>
		[.. ini.Walk().Where("run").Where(e => Names(e.Entry, shader.Name))];

	public static void Rewrite(ScopedEntry call, TtlShader shader)
	{
		call.Container.InsertRange(call.Container.IndexOf(call.Entry), shader.Lines());
		call.Entry.Value = ZzmiTtl.Draw;
	}

	public static bool IsStillUsed(ModContext mod, IniSection shader) =>
		mod.Ini.Namespace is not null ||
		Named(mod.Ini, shader.Name) ||
		mod.Workspace.Mods.Any(other => other.IniPath != mod.IniPath && Named(other.Ini, shader.Name));

	private static bool Named(IniDocument ini, string name) => ini.Walk().Any(e => Names(e.Entry, name));

	private static bool Names(IniEntry entry, string name) => entry.ValueCode.Trim().Equals(name, StringComparison.OrdinalIgnoreCase);
}
