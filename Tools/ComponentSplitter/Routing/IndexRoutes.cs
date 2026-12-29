using ZZMI_Hub.Core.Buffers;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.ComponentSplitter.Copies;
using ZZMI_Hub.Tools.Shared.Buffers;

namespace ZZMI_Hub.Tools.ComponentSplitter.Routing;

internal sealed class IndexRoutes
{
	private sealed record Use(List<ResourceInfo> Resources, List<(DrawCall Draw, DrawState State)> Draws);

	private readonly Dictionary<string, (DrawRouting Routing, int IndexCount)> _byResource = new(StringComparer.OrdinalIgnoreCase);

	public static IndexRoutes Build(ModContext mod, string step, IReadOnlyList<OverrideInfo> overrides, SkinScores skins, IReadOnlyList<string> pieces, BufferUser user)
	{
		var routes = new IndexRoutes();
		foreach (var (path, (resources, draws)) in Bound(mod, overrides))
		{
			var resource = resources[0];
			var indices = IndexBuffer.Read(mod.Files.Read(path), resource.Format);
			var routing = DrawRouting.Route(indices, draws.Select(d => (Range(d.Draw, indices.Length), skins.For(d.State))));
			Warn(mod, step, ReportSubject.Of(resource.Section), routing, pieces);

			var names = routing.Reordered
				? Write(mod, step, user, path, resources, routing, IndexBuffer.Write(indices, resource.Format))
				: resources.Select(r => r.Name);
			foreach (var name in names)
				routes._byResource[name] = (routing, indices.Length);
		}

		return routes;
	}

	private static void Warn(ModContext mod, string step, ReportSubject about, DrawRouting routing, IReadOnlyList<string> pieces)
	{
		routing.Warnings.ForEach(w => mod.Report.Add(ReportLevel.Warning, step, w, about));
		foreach (var (piece, count) in routing.Unsupported)
			mod.Report.Warning(step, about, MessageCode.TrianglesUseMissingBones, count, pieces[piece]);
	}

	private static List<string> Write(ModContext mod, string step, BufferUser user, string path, List<ResourceInfo> resources, DrawRouting routing, byte[] data)
	{
		var names = resources.Select(r => r.Name).ToList();
		var outcome = Place(mod, step, user, path, resources, data);
		if (outcome == WriteOutcome.Written)
			mod.Report.Change(step, ReportSubject.Of(resources[0].Section), MessageCode.TrianglesRegrouped, resources[0].FileName);
		if (outcome != WriteOutcome.Conflict)
			return names;

		if (resources.All(r => OwnCopy.CanMake(mod, user, r)))
			return [.. resources.Select(r => OwnCopy.Make(mod, step, user, r, data)!.Name)];

		SharedBufferWrite.WarnLeft(mod, step, resources[0].Section, path);
		routing.KeepWhole();
		return names;
	}

	private static WriteOutcome Place(ModContext mod, string step, BufferUser user, string path, List<ResourceInfo> resources, byte[] data)
	{
		if (!mod.Files.MustStay(path, data))
			return mod.Files.WriteShared(path, data);

		if (!resources.All(r => OwnCopy.CanMove(mod, r)))
			return WriteOutcome.Conflict;

		resources.ForEach(r => OwnCopy.Move(mod, step, user, r, data));
		return WriteOutcome.Written;
	}

	public IReadOnlyDictionary<int, DrawRange> For(string indexBuffer, DrawCall draw) =>
		_byResource.TryGetValue(indexBuffer, out var route)
			? route.Routing.For(Range(draw, route.IndexCount))
			: new Dictionary<int, DrawRange>();

	private static Dictionary<string, Use> Bound(ModContext mod, IReadOnlyList<OverrideInfo> overrides)
	{
		var bound = new Dictionary<string, Use>(ModFiles.PathComparer);
		foreach (var owner in overrides)
		{
			var buffers = new List<ScopedEntry>();
			foreach (var entry in mod.NamespaceAnalysis.Expand(owner.Section))
			{
				if (entry.Entry.Is("ib"))
					buffers.Add(entry);
				else if (DrawCall.From(entry) is { } draw && CopyDraws.IsIndexed(draw))
					Add(mod, bound, IndexBindings.Reaching(buffers, entry), entry, draw);
			}
		}

		return bound;
	}

	private static void Add(ModContext mod, Dictionary<string, Use> bound, List<IndexBindings.Bound> reaching, ScopedEntry entry, DrawCall draw)
	{
		foreach (var (i, reached) in reaching.Index())
		{
			if (mod.NamespaceAnalysis.ResourceNamed(ModAnalysis.ResourceName(reached.Buffer.Entry.ValueCode)) is not { FullPath: { } path } resource || !mod.Files.Exists(path))
				continue;

			if (!bound.TryGetValue(path, out var known))
				bound[path] = known = new Use([], []);

			if (!known.Resources.Contains(resource))
				known.Resources.Add(resource);

			var replaced = reaching.Skip(i + 1).Where(later => later.Rest.Count == 1).SelectMany(later => later.Rest);

			known.Draws.Add((draw, new DrawState(BranchKeys.Of(reached.Buffer.Scope.Concat(entry.Scope)), BranchKeys.Of(replaced))));
		}
	}

	private static DrawRange Range(DrawCall draw, int indexCount) =>
		draw.Kind == DrawKind.IndexedAuto ? new DrawRange(indexCount, 0, 0) : new DrawRange(draw.Count, draw.Start, draw.BaseVertex);
}
