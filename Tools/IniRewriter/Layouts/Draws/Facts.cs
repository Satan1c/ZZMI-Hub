using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;

internal readonly record struct DrawFact(ScopedEntry? Line, string? PositionResource, int? Vertices, bool IsSwapped = false);

internal static class Facts
{
	public static IReadOnlyList<DrawFact> Read(LayoutRun run, ComponentSections component)
	{
		var roots = component.Position.Concat(component.Blend).ToList();
		var entries = roots.SelectMany(run.Mod.NamespaceAnalysis.Expand).DistinctBy(e => e.Entry).ToList();

		var draws = entries.Where("draw").Select(line => Fact(run, entries, line)).ToList();
		if (draws.Count == 0 && entries.Where("vb0").FirstOrDefault() is { } bare)
			draws.Add(new DrawFact(null, ModAnalysis.ResourceName(bare.Entry.ValueCode), null));

		return draws;
	}

	private static DrawFact Fact(LayoutRun run, List<ScopedEntry> entries, ScopedEntry draw)
	{
		var position = BufferBinds.Of(run, entries.TakeWhile(e => e.Entry != draw.Entry).Where("vb0"), draw.Scope);
		var name = position?.Plain is { } value ? ModAnalysis.ResourceName(value) : null;

		return new DrawFact(draw, name, CountOf(draw), position is { IsToggled: true });
	}

	private static int? CountOf(ScopedEntry draw) =>
		int.TryParse(draw.Entry.ValueCode.Split(',')[0], out var count) ? count : null;
}
