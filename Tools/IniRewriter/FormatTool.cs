using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Layouts;
using ZZMI_Hub.Tools.IniRewriter.Menus;
using ZZMI_Hub.Tools.IniRewriter.Names;
using ZZMI_Hub.Tools.IniRewriter.Names.Style;
using ZZMI_Hub.Tools.IniRewriter.Rules;
using ZZMI_Hub.Tools.IniRewriter.Rules.Lines;
using ZZMI_Hub.Tools.IniRewriter.Simplify;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter;

public sealed class FormatTool : ITool
{
	public static readonly ToolOption MenuOption = ToolOption.Choice(
		"menu", "What to do with an in-game toggle menu: keep it, move it below everything else, or remove it", "keep", "keep", "bottom", "remove");

	public static readonly ToolOption MenuKeysOption = new(
		"menu-keys", "When menu is set to remove, also remove the keys that switch toggles; each toggle's states are written above it");

	public static readonly ToolOption RenameSectionsOption = ToolOption.Choice(
		"rename-sections", "Give override and command list sections named after hashes or counters a name that says what they are", "on", "on", "off");

	public static readonly ToolOption RenameResourcesOption = ToolOption.Choice(
		"rename-resources", "Give resource sections named after hashes or counters a name that says what they hold", "on", "on", "off");

	public static readonly ToolOption NameStyleOption = ToolOption.Choice(
		"name-style",
		"How new names are written: joined (TextureOverrideYanagiBodyA, ResourceYanagiBodyDiffuse) or spaced (TextureOverride Yanagi BodyA, Resource.BodyA.Diffuse)",
		"joined", "joined", "spaced");

	public static readonly ToolOption SimplifyOption = ToolOption.Choice(
		"simplify", "Simplify conditions and if trees", "on", "on", "off");

	public static readonly ToolOption PruneOption = ToolOption.Choice(
		"prune", "Remove sections that do nothing: overrides with only hash and match lines, empty sections and unused resources", "on", "on", "off");
	public static readonly ToolOption ReorderDrawsOption = ToolOption.Choice(
		"reorder-draws", "Let simplify reorder draw calls within a run of if blocks when that gives a smaller tree", "on", "on", "off");

	public string Id => ToolIds.Format;

	public string Summary => "Repair .ini files and bring old layouts to the current one, leaving everything else as it is";

	public IReadOnlyList<ToolOption> Options => [MenuOption, MenuKeysOption, RenameSectionsOption, RenameResourcesOption, NameStyleOption, SimplifyOption, PruneOption, ReorderDrawsOption];

	public bool ChangesFiles => true;

	public IModStep Create(ToolServices services, ToolSettings settings)
	{
		var index = OptionalFixerData.Of(services);

		return new FormatStage(new IniRewriteStep(RewriteOptions.For(index) with
		{
			Indent = new TabIndentRule(),
			Menu = new MenuRule(Enum.Parse<MenuMode>(settings.Choice(MenuOption), ignoreCase: true), settings.Flag(MenuKeysOption.Name)),
			Rename = RenameOf(index, settings),
			Skips = SkipsOf(index, settings),
			Simplify = SimplifyOf(settings),
			Prune = PruneOf(index, settings),
		}));
	}

	public static IModStep CreateParts(ToolServices services, ToolSettings settings) =>
		new FormatStage(new IniRewriteStep(PartsOf(OptionalFixerData.Of(services), settings)), followUp: true);

	public static IModStep CreateTidy(ToolServices services, ToolSettings settings)
	{
		var index = OptionalFixerData.Of(services);

		return new FormatStage(new IniRewriteStep(PartsOf(index, settings) with
		{
			Simplify = SimplifyOf(settings),
			Prune = PruneOf(index, settings),
		}), followUp: true);
	}

	private static RewriteOptions PartsOf(FixerIndex? index, ToolSettings settings) =>
		new() { Rules = [], Layout = new PartsRule(index), Skips = SkipsOf(index, settings) };

	private static RedundantSkips SkipsOf(FixerIndex? index, ToolSettings settings) => new(index, removeSections: IsOn(settings, PruneOption));

	private static SimplifyRule? SimplifyOf(ToolSettings settings) =>
		IsOn(settings, SimplifyOption) ? new SimplifyRule(IsOn(settings, ReorderDrawsOption)) : null;

	private static PruneRule? PruneOf(FixerIndex? index, ToolSettings settings) => IsOn(settings, PruneOption) ? new PruneRule(index) : null;

	private static RenameRule? RenameOf(FixerIndex? index, ToolSettings settings)
	{
		var options = new RenameOptions(
			IsOn(settings, RenameSectionsOption),
			IsOn(settings, RenameResourcesOption),
			Enum.Parse<NameStyle>(settings.Choice(NameStyleOption), ignoreCase: true));

		return options.Sections || options.Resources ? new RenameRule(index, options) : null;
	}

	private static bool IsOn(ToolSettings settings, ToolOption option) => settings.Choice(option).Equals("on", StringComparison.OrdinalIgnoreCase);
}
