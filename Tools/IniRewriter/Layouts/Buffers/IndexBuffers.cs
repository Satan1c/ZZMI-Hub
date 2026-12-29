using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Overrides;
using ZZMI_Hub.Tools.IniRewriter.Layouts.Parts;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Ini.Skips;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;

internal static class IndexBuffers
{
	private static readonly string[] BareKeys = ["hash", "handling", "ib", "drawindexed"];

	public static bool HasBare(ComponentSections component) => component.Ib.Any(IsBare);

	public static void Convert(LayoutRun run, ComponentSections component, bool oldStyle)
	{
		if (!oldStyle)
			return;

		var layout = Split(run, component);

		if (layout.Bare.Count > 0 && !HiddenByBlend(run, component, layout))
			return;

		ConvertParts(run, component, layout);

		foreach (var section in layout.Bare)
			Remove(run, component, section);
	}

	private sealed record IbSplit(
		List<IniSection> Bare, List<IniSection> Parts, List<IniSection> Listed, List<IniSection> Toggled, string? Condition, bool Drawn);

	private static IbSplit Split(LayoutRun run, ComponentSections component)
	{
		var bare = BareOf(component);
		var others = component.Ib.Except(bare).ToList();
		var condition = bare.Count > 0 ? Wrapped(bare[0])?.Condition : null;

		var listed = BoundParts.Listed(run, others);
		var toggled = BoundParts.Toggled(others.Except(listed));

		return new IbSplit(bare, IniNodes.IbParts(others).ToList(), listed, toggled, condition, bare.Any(HasDraw));
	}

	private static void ConvertParts(LayoutRun run, ComponentSections component, IbSplit layout)
	{
		if (layout.Condition is null)
		{
			foreach (var part in layout.Parts)
				ConvertPart(run, component, part, layout.Drawn);
		}

		foreach (var part in Taking(layout))
			BoundParts.Take(run, component, part, layout.Condition, layout.Drawn);
	}

	private static bool HasDraw(IniSection bare) => Held(bare).OfType<IniEntry>().Any(e => e.Is("drawindexed"));

	private static List<IniSection> Taking(IbSplit layout)
	{
		if (layout.Bare.Count == 0)
			return [];

		return layout.Condition is null ? [.. layout.Listed, .. layout.Toggled] : [.. layout.Parts, .. layout.Listed, .. layout.Toggled];
	}

	private static bool HiddenByBlend(LayoutRun run, ComponentSections component, IbSplit layout)
	{
		var blends = BlendOverrides.Of(run, component);

		if (BlendCoverage.Covers(run.Mod, blends, [.. layout.Parts, .. layout.Listed], layout.Condition))
			return true;

		if (BlendSkips.Add(run.Mod, blends, layout.Condition) is not { } blend)
		{
			run.Warning(layout.Bare[0], MessageCode.IbSkipNotCovered, component.Name);
			return false;
		}

		run.Edited(component, blend, MessageCode.Added, "`handling = skip`");
		return true;
	}

	private static bool IsBare(IniSection section) =>
		IniNodes.OnlyHasKeys(section, BareKeys)
		&& HidesOnly(section)
		&& IniNodes.TopLevel(section, "drawindexed") is null or "auto"
		|| Wrapped(section) is not null;

	private static bool HidesOnly(IniSection section) =>
		IniNodes.TopLevel(section, "ib") is { } ib
			? IniNodes.IsNull(ib) && IniNodes.TopLevel(section, "handling") is null or "skip"
			: IniNodes.TopLevel(section, "handling") == "skip";

	private static List<IniSection> BareOf(ComponentSections component)
	{
		var bare = component.Ib.Where(IsBare).ToList();

		return bare.Where(b => Wrapped(b)?.Condition?.Trim() == Wrapped(bare[0])?.Condition?.Trim()).ToList();
	}

	private static IniBranch? Wrapped(IniSection section)
	{
		if (section.Body.OfType<IniConditional>().ToList() is not [{ Branches: [{ Kind: BranchKind.If } branch] }]
			|| !IniNodes.OnlyHasKeys(section.Body.Where(n => n is not IniConditional), ["hash"])
			|| !IniNodes.OnlyHasKeys(branch.Body, ["handling", "drawindexed"]))
			return null;

		return KeyValue(branch.Body, "handling") == "skip" && KeyValue(branch.Body, "drawindexed") is null or "auto" ? branch : null;
	}

	private static string? KeyValue(List<IniNode> body, string key) => body.OfType<IniEntry>().FirstOrDefault(e => e.Is(key))?.ValueCode.Trim();

	private static List<IniNode> Held(IniSection bare) => Wrapped(bare)?.Body ?? bare.Body;

	private static void ConvertPart(LayoutRun run, ComponentSections component, IniSection part, bool drawRemoved)
	{
		var binds = BindsOf(run, part);

		PartCounts.Fill(run, component, part);

		if (binds is { IsToggled: true })
		{
			if (drawRemoved && AddDraw(part))
				ReportAddedDraw(run, component, part);

			return;
		}

		var ib = binds?.Plain ?? IniNodes.TopLevel(part, "ib")!;
		if (IniNodes.IsNull(ib))
			return;

		var draws = AutoDraw(part) is not null || (drawRemoved && !IniNodes.HasKey(part, KeyNames.DrawIndexed));
		if (draws && IndexCounts.Of(run.Mod, ib) is { } indices && HiddenParts.IsHidden(indices))
		{
			Hide(run, component, part);
			return;
		}

		var added = drawRemoved && AddDraw(part);
		var counted = CountDraw(run, component, part, ib);
		if (added && !counted)
			ReportAddedDraw(run, component, part);
	}

	private static BufferBinds? BindsOf(LayoutRun run, IniSection part)
	{
		var draw = AutoDraw(part);

		return BufferBinds.Of(run, run.Mod.NamespaceAnalysis.Expand(part).TakeWhile(e => e.Entry != draw).Where("ib"), []);
	}

	private static void ReportAddedDraw(LayoutRun run, ComponentSections component, IniSection part) =>
		run.Edited(component, part, MessageCode.Added, $"`{KeyNames.DrawIndexed} = auto`");

	private static void Hide(LayoutRun run, ComponentSections component, IniSection part)
	{
		part.Body.RemoveAll(n => n is IniEntry e && (e.Is("ib") || e.Is(KeyNames.DrawIndexed)));
		run.Edited(component, part, MessageCode.Dropped, "`ib` and `DrawIndexed`: the part is a single triangle, so it is hidden");
	}

	private static bool AddDraw(IniSection part)
	{
		if (IniNodes.HasKey(part, KeyNames.DrawIndexed))
			return false;

		IniNodes.AddBeforeTail(part.Body, new IniEntry(KeyNames.DrawIndexed, "auto"));
		return true;
	}

	private static bool CountDraw(LayoutRun run, ComponentSections component, IniSection part, string ib)
	{
		if (AutoDraw(part) is not { } draw || IndexCounts.Of(run.Mod, ib) is not { } count)
			return false;

		draw.Value = $"{count}, 0, 0";
		run.Edited(component, part, MessageCode.DrawCounted, part.Name, count);
		return true;
	}

	private static IniEntry? AutoDraw(IniSection part) =>
		part.Body.OfType<IniEntry>()
			.FirstOrDefault(e => e.Is("drawindexed") && e.ValueCode.Trim().Equals("auto", StringComparison.OrdinalIgnoreCase));

	private static void Remove(LayoutRun run, ComponentSections component, IniSection section)
	{
		run.Remove(section);
		component.Ib.Remove(section);
		run.Edited(component, section, MessageCode.IbSectionRemoved, component.Name);
	}
}
