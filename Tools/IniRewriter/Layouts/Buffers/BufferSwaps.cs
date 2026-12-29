using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;

internal static class BufferSwaps
{
	public static bool CanMove(LayoutRun run, IniSection section, IReadOnlyList<DrawSite> sites)
	{
		var entries = run.Mod.NamespaceAnalysis.Expand(section).Where(DrawSite.IsVertexBind).ToList();

		return !HaveNested(sites)
			&& entries.All(e => e.Section == section ? sites.Any(s => s.Holds(e)) : IsPlainFor(e, sites));
	}

	public static bool AreIn(ComponentSections component, IniSection section) =>
		component.Position.Concat(component.Blend).Where(s => s != section)
			.Any(s => s.Walk().Any(e => DrawSite.IsVertexBind(e) && e.Scope.Any(b => !DrawSite.IsGuard(b.Branch))));

	public static bool HaveSteadyConditions(LayoutRun run, IEnumerable<IniSection> sections, IEnumerable<VertexBuffers> buffers)
	{
		var read = buffers.SelectMany(b => b.Conditions).SelectMany(IniVariables.Names).ToHashSet(StringComparer.OrdinalIgnoreCase);

		return read.Count == 0
			|| !sections.SelectMany(run.Mod.NamespaceAnalysis.Expand).SelectMany(e => IniVariables.Names(e.Entry.Key)).Any(read.Contains);
	}

	private static bool HaveNested(IReadOnlyList<DrawSite> sites) =>
		sites.Any(outer => sites.Any(inner => inner != outer && BranchPaths.Encloses(outer.Toggles, inner.Toggles)));

	private static bool IsPlainFor(ScopedEntry bind, IReadOnlyList<DrawSite> sites) =>
		sites.Any(s => BranchPaths.Encloses(bind.Scope, s.Draw.Scope));
}
