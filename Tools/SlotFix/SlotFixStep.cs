using System.Runtime.CompilerServices;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Data.Glow.Layouts;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Ini.Skips;
using ZZMI_Hub.Tools.Shared.Ini.Unused;
using ZZMI_Hub.Tools.SlotFix.Glow;
using ZZMI_Hub.Tools.SlotFix.Lines;
using ZZMI_Hub.Tools.SlotFix.Overrides;

namespace ZZMI_Hub.Tools.SlotFix;

public sealed class SlotFixStep(SlotFixOptions options) : IModStep
{
	private readonly ConditionalWeakTable<ModWorkspace, Dictionary<string, bool>> _setUp = [];
	private readonly Lock _opening = new();
	private IGlowLayoutSource? _glow;

	public string Name => ToolIds.SlotFix;

	public void Apply(ModContext mod)
	{
		if (ZzmiSlotFix.IsItself(mod.Ini))
			return;

		var setUp = SetUp(mod);
		if (!options.Fix)
		{
			SlotFixRule.Apply(mod, Name, fix: false);
			Preview(mod, setUp);
			return;
		}

		SlotFixRule.Apply(mod, Name, fix: true);
		Fix(mod, setUp);

		if (options.Prune)
			Prune(mod);
	}

	private void Prune(ModContext mod)
	{
		if (!mod.Report.Entries.Any(e => e.Step == Name && e.Level == ReportLevel.Change))
			return;

		Pruning.Drop(mod, Name);
		DeadSections.Sweep(mod, Name, ModCommandLists.Mods(mod), options.Index);
	}

	private void Fix(ModContext mod, bool setUp)
	{
		var restored = RestoredOverrides.Restore(mod);
		var fingerprint = options.Index is { } index ? ModFingerprint.Of(mod, index) : null;
		var run = new SlotRun(mod, Name, Known(fingerprint), options) { SetUp = setUp };

		if (setUp)
			mod.Report.Info(Name, null, MessageCode.SlotFixAlreadySetUp);

		var context = new SlotPassContext(run, fingerprint, restored, PlaceGlow);

		foreach (var pass in SlotPasses.Ordered)
			pass.RunIfDue(context);
	}

	private void Preview(ModContext mod, bool setUp)
	{
		if (options.Index is not { } index)
		{
			mod.Report.Info(Name, null, MessageCode.TexturesSkipped);
			return;
		}

		var copy = mod.Copy();
		RestoredOverrides.Restore(copy);
		var fingerprint = ModFingerprint.Of(copy, index);
		var copyRun = new SlotRun(copy, Name, Known(fingerprint), options) { SetUp = setUp };
		var components = TextureConversion.Components(copyRun, fingerprint);

		PlaceGlow(copyRun, components);
		TextureConversion.Run(copyRun, fingerprint, components);
		SetTexturesRuns.Drop(copyRun, components);
		LateRegisters.Run(copyRun);
		TextureChecks.Run(copyRun, fingerprint, components);

		foreach (var converted in copy.Report.Entries.Where(e => e.Code == MessageCode.TexturesConverted))
			mod.Report.Info(Name, converted.Subject, MessageCode.OldTextures);

		foreach (var placed in copy.Report.Entries.Where(e => e.Code == MessageCode.GlowPlaced))
			mod.Report.Info(Name, placed.Subject, placed.Message.Code, [.. placed.Message.Args]);

		foreach (var entry in copy.Report.Entries.Where(e => e.Level != ReportLevel.Change))
			mod.Report.AddMissing(entry);
	}

	private bool SetUp(ModContext mod)
	{
		var folders = _setUp.GetValue(mod.Workspace, _ => new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase));

		return folders.TryGetValue(mod.Directory, out var known) ? known : folders[mod.Directory] = SetUpMods.IsSetUp(mod);
	}

	private void PlaceGlow(SlotRun run, List<ComponentSections> components)
	{
		if (GlowLayouts(run.Mod.Workspace.Install) is { } layouts)
			GlowPlacement.Run(run, layouts, components);
	}

	private IGlowLayoutSource? GlowLayouts(LoaderInstall? install)
	{
		lock (_opening)
			return _glow ??= options.Glow?.Invoke(install);
	}

	private static IReadOnlySet<IniSection> Known(ModFingerprint? fingerprint) =>
		fingerprint?.Overrides.Select(o => o.Override.Section).ToHashSet() ?? [];
}
