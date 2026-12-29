using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Draws;
using ZZMI_Hub.Tools.IniRewriter.Rules.Duplicates;
using ZZMI_Hub.Tools.IniRewriter.Simplify;
using ZZMI_Hub.Tools.IniRewriter.Simplify.Expressions;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Overrides;

internal static class VertexOverrides
{
	internal const string TexcoordPass = "DRAW_TYPE == 2 || DRAW_TYPE == 4";
	internal const string SkinningPass = "DRAW_TYPE == 1";

	private static readonly string[] Binds = ["vb0", "vb1", "vb2"];
	private static readonly string[] Leftovers = ["hash", "handling", "filter_index"];

	public static bool Convert(LayoutRun run, ComponentSections component)
	{
		if (!component.Source.HasGeometry)
			return false;

		if (string.IsNullOrEmpty(component.Source.Blend))
			return CheckTextureOverrides(run, component);

		var drawing = Drawing(run, component);
		if (drawing.Count == 0)
			return WarnAboutMissingDraw(run, component);

		if (drawing.Any(DrawSite.IsCurrent))
		{
			run.Bound.AddRange(CurrentBlend.Read(component, drawing));
			foreach (var list in drawing.Where(s => IsInList(component, s) && DrawSite.IsCurrent(s)
				&& s.Walk().Where(KeyNames.CheckTextureOverride)
					.Any(e => e.Entry.ValueCode.Trim().Equals("ib", StringComparison.OrdinalIgnoreCase))
				&& SharedWith(run, component, s).Count == 0))
				ListCallers.FollowCurrentLods(run, component, list);

			ConvertInlineLods(run, component);
			return false;
		}

		if (drawing.Count == 1)
		{
			var leavesParts = SkinningSkips.LeavesParts(run, component);

			if (!Rewrite(run, component, drawing[0]))
				return false;

			if (leavesParts)
				SkinningSkips.Narrow([.. BlendOverrides.Of(run, component), .. drawing.Where(s => IsInList(component, s))]);

			ConvertInlineLods(run, component);
			return true;
		}

		run.Warning(drawing[0], MessageCode.LayoutNotRecognised, component.Name);
		return false;
	}

	private static void ConvertInlineLods(LayoutRun run, ComponentSections component)
	{
		var baseBuffers = run.Bound.Where(b => b.Component == component).ToList();

		foreach (var lod in run.Ini.Sections.Where(s => !component.Blend.Contains(s)
			&& CommandLists.IsLodOverride(run, s, component, component.Blend) && !DrawSite.IsCurrent(s)))
		{
			if (DrawSite.Find(lod) is not [var site] || !BufferSwaps.CanMove(run, lod, [site])
				|| VertexBuffers.Read(run, lod, site, LodTexcoord(run, component, lod, site)) is not { } buffers
				|| !BufferSwaps.HaveSteadyConditions(run, [lod], [buffers])
				|| !baseBuffers.Any(b => b.Matches(buffers.Position.First, null, buffers.Blend.First, buffers.Draw.ValueCode)))
				continue;

			Move(site, lod, lod, buffers, onlyDraws: false);
			run.Edited(component, lod, MessageCode.LayoutConverted, component.Name, "Blend");
		}
	}

	private static BufferBinds? LodTexcoord(LayoutRun run, ComponentSections component, IniSection lod, DrawSite site)
	{
		if (BufferBinds.Of(run, OwnTexcoords(run, lod, site), site.Toggles) is { } own)
			return own;

		var hash = lod.Setting("hash")!;
		var hashes = run.Index.Find(hash).Where(r => r.Lod is not null && r.Owner == component.Name && r.Kind == HashKind.Blend)
			.Select(r => r.Component.Texcoord).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
		var name = lod.Name.EndsWith("Blend", StringComparison.OrdinalIgnoreCase) ? lod.Name[..^"Blend".Length] + "Texcoord" : null;
		var matches = run.Ini.Sections.Where(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
			|| s.Setting("hash") is { } texcoordHash && hashes.Contains(texcoordHash)).ToList();

		return matches is [var texcoord] && IniNodes.OnlyHasKeys(texcoord, ["hash", "vb1"])
			&& texcoord.Walk().Where("vb1").ToList() is [var bind] && bind.Entry.Modifiers.Count == 0
			? BufferBinds.Of(run, [bind], site.Toggles)
			: null;
	}

	private static List<IniSection> Drawing(LayoutRun run, ComponentSections component)
	{
		var overrides = component.Position.Concat(component.Blend).ToList();
		var drawing = overrides.Where(s => IniNodes.HasKey(s, "draw")).ToList();

		return drawing.Count > 0 ? drawing : CommandLists.Reached(run, overrides).Where(s => IniNodes.HasKey(s, "draw")).ToList();
	}

	private static bool WarnAboutMissingDraw(LayoutRun run, ComponentSections component)
	{
		var overrides = component.Position.Concat(component.Blend).ToList();
		var binds = overrides.SelectMany(run.Mod.NamespaceAnalysis.Expand).Where(e => Binds.Any(e.Entry.Is)).ToList();

		if (binds.Count > 0)
			run.Warning(overrides[0], MessageCode.LayoutDrawNotFound, component.Name);

		return false;
	}

	private static bool CheckTextureOverrides(LayoutRun run, ComponentSections component)
	{
		var positions = component.Position
			.Where(p => IniNodes.HasKey(p, "vb0") && !IniNodes.HasKey(p, "checktextureoverride")).ToList();

		foreach (var position in positions)
		{
			position.Set(KeyNames.CheckTextureOverride, "ib", after: "vb0");
			run.Edited(component, position, MessageCode.Added, "`CheckTextureOverride = ib`");
		}

		return positions.Count > 0;
	}

	private static bool Rewrite(LayoutRun run, ComponentSections component, IniSection source)
	{
		if (SharedWith(run, component, source) is { Count: > 0 } sharers)
		{
			WarnAboutShared(run, component, source, sharers);
			return false;
		}

		var kind = component.Position.Contains(source) ? "Position" : "Blend";

		if (Convert(run, component, source) is not { } target)
		{
			run.Warning(source, MessageCode.LayoutNotRecognised, component.Name);
			return false;
		}

		RemoveEmptyPositions(run, component, target);
		run.Edited(component, target, MessageCode.LayoutConverted, component.Name, kind);

		if (target == source && component.Position.Contains(source))
		{
			component.Blend.ForEach(run.Remove);
			Rename(run, component, source);
		}
		else if (IsInList(component, source))
			ListCallers.Follow(run, component, source);

		return true;
	}

	private static IniSection? Convert(LayoutRun run, ComponentSections component, IniSection source)
	{
		if (ConvertSites(run, component, source) is { } target)
			return target;

		if (component.Blend.Contains(source) && ToggleSkinning.TryConvert(source, component.Texcoord))
			return source;

		return ConvertJoined(run, component, source);
	}

	private static IniSection? ConvertJoined(LayoutRun run, ComponentSections component, IniSection source)
	{
		var original = source.Clone();

		if (new SectionSimplifier(Conditions.Of(run.Mod), reorder: false).Run(source).Count == 0)
			return null;

		if (ConvertSites(run, component, source) is { } target)
			return target;

		source.Body.Clear();
		source.Body.AddRange(original.Body);

		return null;
	}

	private static IniSection? ConvertSites(LayoutRun run, ComponentSections component, IniSection source)
	{
		var sites = DrawSite.Find(source);
		var target = TargetOf(component, source, sites);

		if (ReadBuffers(run, component, source, target, sites) is not { } buffers)
			return null;

		foreach (var (site, found) in sites!.Zip(buffers))
			ConvertSite(run, component, site, source, target, found);

		return target;
	}

	private static bool IsInList(ComponentSections component, IniSection source) =>
		!component.Position.Contains(source) && !component.Blend.Contains(source);

	private static List<ModContext> SharedWith(LayoutRun run, ComponentSections component, IniSection source) =>
		IsInList(component, source) ? CommandLists.SharedWith(run, source, component, [.. component.Position, .. component.Blend]) : [];

	private static void WarnAboutShared(LayoutRun run, ComponentSections component, IniSection source, List<ModContext> sharers)
	{
		if (sharers.Contains(run.Mod))
			run.Warning(source, MessageCode.LayoutSharedCommandList, component.Name, source.Name);
		else
			run.Warning(
				source,
				MessageCode.LayoutListSharedAcrossInis,
				component.Name,
				source.Name,
				string.Join(", ", sharers.Select(mod => mod.Name)));
	}

	private static IniSection TargetOf(ComponentSections component, IniSection source, List<DrawSite>? sites) =>
		IsInList(component, source) || component.Blend.Contains(source) || CanReplaceBlend(component, sites)
			? source
			: component.Blend.FirstOrDefault() ?? source;

	private static bool CanReplaceBlend(ComponentSections component, List<DrawSite>? sites) =>
		component.Blend is [var blend] && IniNodes.OnlyHasKeys(blend, ["hash"]) && sites?.Any(s => s.Wrapped) == true;

	private static List<VertexBuffers>? ReadBuffers(
		LayoutRun run, ComponentSections component, IniSection source, IniSection target, List<DrawSite>? sites)
	{
		if (sites is null || target != source && (sites.Count > 1 || sites[0].Wrapped)
			|| !BufferSwaps.CanMove(run, source, sites) || BufferSwaps.AreIn(component, source))
			return null;

		var buffers = sites.Select(site => VertexBuffers.Read(run, source, site, TexcoordBinds(run, component, source, site)))
			.OfType<VertexBuffers>().ToList();

		IniSection[] running = [source, .. component.Position, .. component.Blend, .. component.Texcoord];

		return buffers.Count == sites.Count && BufferSwaps.HaveSteadyConditions(run, running, buffers) ? buffers : null;
	}

	private static void ConvertSite(
		LayoutRun run, ComponentSections component, DrawSite site, IniSection source, IniSection target, VertexBuffers buffers)
	{
		Move(site, source, target, buffers, onlyDraws: component.Position.Contains(source));

		run.Bound.Add(
			BoundBuffers.Of(
				component, buffers.Position.First, buffers.Texcoord.First, buffers.Blend.First, buffers.Draw.ValueCode, converted: true));
	}

	private static void Move(DrawSite site, IniSection source, IniSection target, VertexBuffers buffers, bool onlyDraws)
	{
		var commands = site.Commands(onlyDraws);
		var block = SkinningBlock(buffers, commands, onlyDraws ? [] : site.Behind());
		var carried = site.Carried.Select(c => IniNodes.Fresh(c.Entry)).ToList();

		site.RemoveMoved(commands);
		var comments = source.Comments().ToList();
		site.RemoveOld();
		var orphaned = comments.Except(source.Comments()).ToList();

		var container = target == source ? site.Container : target.Body;
		var moved = target == source ? [] : MoveInto(target, source);

		EnsureSkip(container);
		IniNodes.AddToEnd(container, [.. carried, .. moved, .. orphaned, block]);
	}

	private static BufferBinds? TexcoordBinds(LayoutRun run, ComponentSections component, IniSection source, DrawSite site)
	{
		var overrides = component.Texcoord
			.GroupBy(s => s.Setting("hash"), StringComparer.OrdinalIgnoreCase)
			.Select(same => RunOrder.Of(same).SelectMany(s => TexcoordLines(run, s)).ToList())
			.Where(lines => lines.Count > 0)
			.ToList();
		var bound = overrides.FirstOrDefault(lines => lines.Any(e => BranchPaths.Encloses(e.Scope, site.Toggles))) ?? overrides.FirstOrDefault();

		return BufferBinds.Of(run, [.. OwnTexcoords(run, source, site), .. bound ?? []], site.Toggles);
	}

	private static IEnumerable<ScopedEntry> OwnTexcoords(LayoutRun run, IniSection section, DrawSite site) =>
		site.Reaching(TexcoordLines(run, section));

	private static IEnumerable<ScopedEntry> TexcoordLines(LayoutRun run, IniSection section) =>
		run.Mod.NamespaceAnalysis.Expand(section).Where("vb1").Where(e => !string.IsNullOrWhiteSpace(e.Entry.ValueCode));

	private static List<IniNode> MoveInto(IniSection target, IniSection source)
	{
		target.Body.RemoveAll(n => n is IniEntry e && Binds.Any(e.Is));

		return [.. TakeOver(source, n => n is IniEntry e && !Leftovers.Any(e.Is)).Cast<IniEntry>().Select(IniNodes.Fresh)];
	}

	private static List<IniNode> TakeOver(IniSection source, Func<IniNode, bool> wanted)
	{
		var taken = source.Body.Where(wanted).ToList();
		source.Body.RemoveAll(taken.Contains);

		return taken;
	}

	internal static void Merge(LayoutRun run, IniSection position, IniSection blend)
	{
		var taken = TakeOver(position, n => n is IniConditional || n is IniEntry e && !Leftovers.Any(e.Is));
		var moved = Fresh(taken).Where(n => !IsRepeat(blend, n)).ToList();

		IniNodes.AddToEnd(blend.Body, moved);
		run.Remove(position);
	}

	private static bool IsRepeat(IniSection section, IniNode node) => node is IniEntry added
		? section.Body.OfType<IniEntry>().Any(e => e.Is(added.Key) && e.Value?.Trim() == added.Value?.Trim())
		: section.Body.OfType<IniConditional>().Any(b => SameSection.SameBlock(b, (IniConditional)node));

	internal static void EnsureSkip(List<IniNode> container)
	{
		if (!IniNodes.HasEntry(container, "handling"))
			container.Insert(container.FindIndex(n => n is IniEntry e && e.Is("hash")) + 1, new IniEntry("handling", "skip"));
	}

	private static IniConditional SkinningBlock(VertexBuffers buffers, ILookup<DrawSide, IniNode> commands, List<IniNode> behind)
	{
		var texcoordPass = new IniBranch(BranchKind.If, TexcoordPass);
		texcoordPass.Body.AddRange(
			[
				.. buffers.Texcoord.Lines("vb1"),
				.. buffers.Blend.Lines("vb2"),
				.. Fresh(behind),
				new IniEntry(KeyNames.CheckTextureOverride, "ib"),
			]);

		var skinningPass = new IniBranch(BranchKind.ElseIf, SkinningPass);
		skinningPass.Body.AddRange(
			[
				.. Fresh(commands[DrawSide.BeforeBinds]),
				.. buffers.Position.LinesWithComments(),
				.. buffers.Blend.LinesWithComments(),
				.. Fresh(commands[DrawSide.BeforeDraw]),
				new IniEntry(buffers.Draw.Key, buffers.Draw.ValueCode.Trim()),
				.. Fresh(commands[DrawSide.AfterDraw]),
			]);

		var block = new IniConditional();
		block.Branches.AddRange([texcoordPass, skinningPass]);
		return block;
	}

	private static IEnumerable<IniNode> Fresh(IEnumerable<IniNode> nodes) => nodes.Select(n => n is IniEntry e ? IniNodes.Fresh(e) : n.Clone());

	private static void RemoveEmptyPositions(LayoutRun run, ComponentSections component, IniSection target)
	{
		foreach (var position in component.Position.Where(p => p != target && IsEmpty(p)))
			run.Remove(position);
	}

	private static bool IsEmpty(IniSection section) => IniNodes.OnlyHasKeys(section, Leftovers);

	internal static IniSection Rename(LayoutRun run, ComponentSections component, IniSection position)
	{
		position.Set("hash", component.SourceOf(position).Blend!);

		if (!position.Name.EndsWith("Position", StringComparison.OrdinalIgnoreCase))
			return position;

		var name = position.Name[..^"Position".Length] + "Blend";
		if (run.Mod.ResolveSection(name) is not null)
			return position;

		var renamed = position.Clone(name);
		run.Replace(position, renamed);
		return renamed;
	}
}
