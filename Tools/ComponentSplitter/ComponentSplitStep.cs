using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.ComponentSplitter.Copies;
using ZZMI_Hub.Tools.ComponentSplitter.Routing;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Buffers.Layouts;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini.Unused;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.ComponentSplitter;

public sealed class ComponentSplitStep(FixerIndex index, bool slotfixFollows = false) : IModStep
{
	public string Name => ToolIds.Split;

	public void Apply(ModContext mod)
	{
		var plan = mod.Plan(index);
		var splits = plan.Components.Where(c => c.Plan.IsSplit && HasBlendLayouts(mod, c.Plan, c.Resources)).ToList();
		var others = plan.Components.Except(splits).Where(c => !HiddenMatches.IsHidden(mod, plan.Fingerprint, c.Plan.Match)).ToList();

		SharedBufferWrite.KeepOthers(mod, Name, plan.Fingerprint, others, BufferRole.Blend, new HashSet<(ComponentPlan, ResourceInfo)>());

		foreach (var (component, resources) in splits)
			Split(mod, plan.Fingerprint, component, resources);
	}

	private bool HasBlendLayouts(ModContext mod, ComponentPlan plan, ComponentResources resources)
	{
		if (plan.Targets.All(t => t.Latest?.Layouts?.Get(BufferRole.Blend) is not { Elements.Count: 0 }) || resources.Of(BufferRole.Blend).Count == 0)
			return true;

		MissingLayouts.WarnOfBlend(mod, Name, plan, resources);
		return false;
	}

	private void Split(ModContext mod, ModFingerprint fingerprint, ComponentPlan plan, ComponentResources resources)
	{
		var split = Prepare(mod, fingerprint, plan, resources);
		mod.Report.Info(Name, new ReportSubject(plan.Match.Owner), MessageCode.SplitInto, string.Join(", ", plan.Targets.Select(t => t.Name)));

		var claimed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var copies = plan.Targets
			.Select((target, i) => CopiesFor(split, target, i, claimed))
			.SelectMany(c => c)
			.ToList();

		Replace(split, copies, RedundantHides.Drop(split, copies));
	}

	private SplitContext Prepare(ModContext mod, ModFingerprint fingerprint, ComponentPlan plan, ComponentResources resources)
	{
		var overrides = fingerprint.For(plan.Match).ToList();
		var skins = ModSkins.ReadAll(mod, plan.Match, resources);
		if (skins.Count == 0)
			mod.Report.Warning(Name, new ReportSubject(plan.Match.Owner), MessageCode.NoReadableBlend, plan.Targets[0].Name);
		else
			DeclaredLayouts.Remove(mod, Name, resources.DeclaredFor(BufferRole.Blend));

		var scores = new SkinScores([.. skins.SelectMany(s => Bound(s, plan))]);
		var indexOverrides = overrides.Where(o => o.Ref.Kind == HashKind.Ib).Select(o => o.Override).ToList();
		var user = BufferUser.Of(fingerprint, plan.Match, resources);
		var routes = IndexRoutes.Build(mod, Name, indexOverrides, scores, plan.Targets.Select(t => t.Name).ToList(), user);

		return new SplitContext(mod, Name, plan, overrides, skins, routes, user);
	}

	private static IEnumerable<(IReadOnlySet<string> Keys, VertexScores Scores)> Bound(ModSkins skins, ComponentPlan plan)
	{
		var scores = VertexScores.From(skins.Data, skins.Layout, plan);

		return skins.Cases.Select(keys => (keys, scores));
	}

	private IEnumerable<(IniSection Original, IniSection Copy, string? Branch)> CopiesFor(SplitContext split, PlanTarget target, int targetIndex, HashSet<string> claimed)
	{
		if (target.Latest is not { } latest)
		{
			split.Mod.Report.Warning(Name, new ReportSubject(target.Name), MessageCode.PieceNotDrawn);
			yield break;
		}

		var blend = BlendCopies.Create(split, target);
		foreach (var match in split.Overrides)
		{
			foreach (var (copy, branch) in CopiesFor(split, match, targetIndex, target, latest, blend, claimed))
				yield return (match.Override.Section, copy, branch);
		}
	}

	private static IEnumerable<(IniSection, string?)> CopiesFor(SplitContext split, OverrideMatch match, int targetIndex, PlanTarget target, ComponentSnapshot latest, IReadOnlyDictionary<string, string> blend, HashSet<string> claimed)
	{
		if (match.Ref.Kind == HashKind.Texture)
			yield break;

		if (!ComponentHashUpdate.ReadsPartRanges(match))
		{
			if (OverrideCopies.Buffer(split, match, target, latest, blend, claimed) is { } copy)
				yield return (copy, (string?)null);
			yield break;
		}

		var branches = match.Override.PartRefs.Where(r => r.Location == PartLocation.Branch).ToList();
		foreach (var partRef in branches)
			if (OverrideCopies.FlowsTo(split, target, partRef.FirstIndex)
				&& OverrideCopies.Index(split, match, targetIndex, target, latest, partRef, claimed) is { } copy)
				yield return (copy, partRef.FirstIndex.ToString());

		if (branches.Count == 0)
			if (OverrideCopies.Index(split, match, targetIndex, target, latest, null, claimed) is { } copy)
				yield return (copy, null);
	}

	private void Replace(SplitContext split, List<(IniSection Original, IniSection Copy, string? Branch)> allCopies, List<(IniSection Original, IniSection Copy, string? Branch)> keptCopies)
	{
		var ini = split.Mod.Ini;
		var originals = allCopies.Select(c => c.Original).Distinct().ToList();
		var redundant = originals.Except(keptCopies.Select(c => c.Original)).ToList();

		foreach (var original in originals.Except(redundant))
		{
			var group = OrderedGroup(keptCopies, original);
			var anchor = original;
			foreach (var (_, copy, _) in group)
			{
				ini.InsertAfter(anchor, copy);
				anchor = copy;
			}

			ini.Sections.Remove(original);
			split.Mod.IniEdited(Name, ReportSubject.Of(original), MessageCode.SplitInto, string.Join(", ", group.Select(c => c.Copy.Name)));
		}

		foreach (var original in redundant)
			SectionRemoval.RemoveUnused(ini, original);

		foreach (var unsplit in split.Overrides.Where(o => o.Ref.Kind == HashKind.Texture && !slotfixFollows))
			split.Mod.Report.Warning(Name, ReportSubject.Of(unsplit.Override.Section), MessageCode.SplitTextureOverrideLeft);
	}

	private static List<(IniSection Original, IniSection Copy, string? Branch)> OrderedGroup(List<(IniSection Original, IniSection Copy, string? Branch)> copies, IniSection original) =>
		copies
			.Where(c => c.Original == original)
			.OrderBy(c => !c.Copy.Name.Equals(original.Name, StringComparison.OrdinalIgnoreCase))
			.ToList();
}
