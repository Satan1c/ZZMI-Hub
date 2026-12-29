using ZZMI_Hub.Cli;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Host;
using ZZMI_Hub.Host.Presets;
using ZZMI_Hub.Output;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Commands;

internal sealed class PresetsCommand : ICommand
{
	public string Name => "presets";

	public string Summary => "List presets, or save and delete your own, e.g. `presets save mine fix,lod --set mode=declare`";

	public string Usage => "[save <id> <tool,preset,...> [--summary <text>] [--set \"name=value, ...\"] | delete <id>]";

	public IReadOnlyCollection<string> KnownOptions { get; } = ["summary", "set"];

	public IReadOnlySet<string> ValuedOptions { get; } = new HashSet<string>(["summary", "set"]);

	public string Folder { get; init; } = AppFolders.Presets;

	public int Run(CommandArgs args) => args.Positional switch
	{
		["save", var id, var chain, ..] => Save(id, chain, args),
		["delete", var id, ..] => Delete(id),
		[] => List(),
		_ => Fail($"Usage: presets {Usage}"),
	};

	private int List()
	{
		var (registry, problems) = ToolCatalog.Load(Folder);
		foreach (var preset in registry.Presets)
		{
			var yours = preset.IsUser ? " (yours)" : "";
			var tools = string.Join(" → ", registry.Resolve(preset.Id).Select(t => t.Id));
			Terminal.Line($"{preset.Id}{yours} = {tools}", ConsoleColor.White);
			Terminal.Line($"  {preset.Summary}");
			foreach (var (name, value) in registry.DefaultsOf(preset.Id))
				Terminal.Line($"  --{name} {value}", ConsoleColor.DarkGray);
		}

		foreach (var problem in problems)
			Terminal.Line(Language.Current.Sentence(problem), ConsoleColor.Yellow);

		return 0;
	}

	private int Save(string id, string chain, CommandArgs args)
	{
		if (Path.GetDirectoryName(Folder) is { } home && !Directory.Exists(home))
			return Fail($"{Wording.Sentence(MessageCode.PathMissing, home)} {Wording.Sentence(MessageCode.AppFolderCliHint)}");

		var settings = Settings(args.List("set"));
		if (RepeatedName(settings) is { } repeated)
			return Fail(Wording.Sentence(MessageCode.PresetSettingRepeated, repeated));

		var preset = new ToolPreset(
			id,
			args.Option("summary") ?? $"Your preset: {chain}",
			[.. chain.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)],
			settings.ToDictionary(setting => setting.Name, setting => setting.Value, StringComparer.OrdinalIgnoreCase),
			IsUser: true);

		try
		{
			UserPresets.Save(Folder, preset);
		}
		catch (MessageException exception)
		{
			return Fail(Language.Current.Sentence(exception.Payload));
		}

		Terminal.Line($"{Wording.Sentence(MessageCode.PresetSaved, id)} {Wording.Sentence(MessageCode.PresetSavedCliHint, id)}", ConsoleColor.Green);
		return 0;
	}

	private int Delete(string id)
	{
		if (!UserPresets.Delete(Folder, id))
			return Fail(Wording.Sentence(MessageCode.PresetNotSaved, id));

		Terminal.Line(Wording.Sentence(MessageCode.PresetDeleted, id), ConsoleColor.Green);
		return 0;
	}

	private static List<(string Name, string Value)> Settings(IEnumerable<string> pairs) => pairs
		.Select(pair => pair.Split('=', 2, StringSplitOptions.TrimEntries))
		.Select(parts => (parts[0], parts.ElementAtOrDefault(1) ?? ""))
		.ToList();

	private static string? RepeatedName(IEnumerable<(string Name, string Value)> settings) =>
		settings.GroupBy(setting => setting.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(same => same.Count() > 1)?.Key;

	private static int Fail(string message)
	{
		Terminal.Error(message);
		return 1;
	}
}
