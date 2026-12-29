using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;

internal sealed record VertexBuffers(BufferBinds Position, BufferBinds Blend, BufferBinds Texcoord, IniEntry Draw)
{
	public static VertexBuffers? Read(LayoutRun run, IniSection section, DrawSite site, BufferBinds? texcoord)
	{
		if (texcoord is null || site.Binds.Where("draw").FirstOrDefault() is not { } draw
			|| Slot(run, section, site, "vb0") is not { } position || Slot(run, section, site, "vb2") is not { } blend)
			return null;

		return new VertexBuffers(position, blend, texcoord, draw.Entry);
	}

	public IEnumerable<string> Conditions => [.. Position.Conditions, .. Blend.Conditions, .. Texcoord.Conditions];

	private static BufferBinds? Slot(LayoutRun run, IniSection section, DrawSite site, string key)
	{
		if (site.Binds.Where(key).FirstOrDefault() is not { } first)
			return null;

		var before = site.Reaching(run.Mod.NamespaceAnalysis.Expand(section).TakeWhile(e => e.Entry != site.Draw.Entry)).Where(key);
		var binds = BufferBinds.Of(run, before, site.Toggles);

		if (binds is null)
			return BufferBinds.Of(run, [first with { Scope = site.Toggles }], site.Toggles);

		return binds.Plain is null ? null : binds;
	}
}
