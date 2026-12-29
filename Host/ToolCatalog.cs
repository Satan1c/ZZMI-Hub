using System.Collections.Frozen;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Host.Presets;
using ZZMI_Hub.Tools.BlendRemapper;
using ZZMI_Hub.Tools.ComponentSplitter;
using ZZMI_Hub.Tools.DhashFilter;
using ZZMI_Hub.Tools.HashUpdater;
using ZZMI_Hub.Tools.IniRewriter;
using ZZMI_Hub.Tools.Inspector;
using ZZMI_Hub.Tools.LayoutConverter;
using ZZMI_Hub.Tools.LodOverrides;
using ZZMI_Hub.Tools.SlotFix;
using ZZMI_Hub.Tools.TexcoordRemapper;
using ZZMI_Hub.Tools.Ttl;

namespace ZZMI_Hub.Host;

public sealed record CatalogLoad(ToolRegistry Registry, IReadOnlyList<Message> Problems);

public static class ToolCatalog
{
	public const string DefaultPresetId = "fix";

	private static readonly FormatTool Format = new();

	public static readonly LintTool Lint = new([SlotFixTool.CreateCheck, TtlTool.CreateCheck]);

	public static readonly IReadOnlyList<ToolStage> Stages =
	[
		new(new InspectorTool()),
		new(Format),
		new(new ComponentSplitterTool()),
		new(new TexcoordRemapperTool()),
		new(new BlendRemapperTool()),
		// The remappers compare the layouts of the version that the mod was made for, so they run before its hashes change.
		new(new HashUpdaterTool()),
		new("format-parts", Format, FormatTool.CreateParts),
		new(new SlotFixTool()),
		new(new DhashFilterTool()),
		new(new TtlTool()),
		// lod moves texture lines to places where slotfix cannot find them, so it runs after the other fixers.
		new(new LodOverridesTool()),
		new("format-tidy", Format, FormatTool.CreateTidy),
		new(new LayoutConverterTool()),
		new(Lint),
	];

	public static readonly FrozenSet<string> ReservedIds =
		new HashSet<string>(["run", "tools", "analyze", "restore", "gen-data", "convert-data", "presets", "messages", "slotfix-check", "lsp", "help"], StringComparer.OrdinalIgnoreCase)
			.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

	public static CatalogLoad Load(string? presetsFolder = null)
	{
		var (presets, unreadable) = UserPresets.Read(presetsFolder ?? AppFolders.Presets);
		var load = Load(presets);
		return load with { Problems = [.. unreadable, .. load.Problems] };
	}

	public static CatalogLoad Load(IEnumerable<ToolPreset> presets)
	{
		var registry = Create();
		var pending = presets.ToList();

		bool added;
		do
		{
			added = false;
			foreach (var preset in pending.ToList().Where(p => TryAdd(registry, p, out _)))
			{
				pending.Remove(preset);
				added = true;
			}
		}
		while (added);

		var problems = pending.Select(p => TryAdd(registry, p, out var reason) ? null : Message.Of(MessageCode.PresetSkipped, p.Id).Because(reason!)).OfType<Message>().ToList();
		return new CatalogLoad(registry, problems);
	}

	public static void Add(ToolRegistry registry, ToolPreset preset)
	{
		if (ReservedIds.Contains(preset.Id))
			throw new MessageException(MessageCode.NameTaken, preset.Id);

		registry.Register(preset);
	}

	private static bool TryAdd(ToolRegistry registry, ToolPreset preset, out Message? reason)
	{
		try
		{
			Add(registry, preset);
			reason = null;
			return true;
		}
		catch (MessageException exception)
		{
			reason = exception.Payload;
			return false;
		}
	}

	public static ToolRegistry Create()
	{
		var registry = new ToolRegistry();
		foreach (var tool in Stages.Select(stage => stage.Tool).Distinct())
			registry.Register(tool);

		return registry.Register(new ToolPreset(
			DefaultPresetId,
			"Bring mods up to the latest game version (format, split, texcoord, blend, hash)",
			[ToolIds.Format, ToolIds.Split, ToolIds.Texcoord, ToolIds.Blend, ToolIds.Hash]));
	}

	public static IReadOnlyList<IModStep> Steps(IReadOnlyList<ITool> tools, ToolServices services, ToolSettings settings) =>
	[
		.. Stages
			.Where(stage => tools.Any(tool => tool.Id == stage.Tool.Id))
			.Select(stage => stage.Create(services, settings.For(stage.Tool.Id))),
	];
}
