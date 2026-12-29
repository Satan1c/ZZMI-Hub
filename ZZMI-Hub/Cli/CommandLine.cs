using System.Reflection;
using ZZMI_Hub.Commands;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Host;
using ZZMI_Hub.Output;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Cli;

internal static class CommandLine
{
	private static readonly CatalogLoad Catalog = ToolCatalog.Load();

	public static readonly IReadOnlyList<ICommand> Commands = Build(Catalog.Registry);

	public static string Version =>
		typeof(CommandLine).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "dev";

	public static int RunGuarded(string[] arguments) => Guarded(() => Run(arguments));

	public static int Guarded(Func<int> command)
	{
		try
		{
			return command();
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			var cause = exception is TypeInitializationException { InnerException: { } inner } ? inner : exception;
			PrintFailure(Message.Describing(cause, MessageCode.CommandFailed));
			Terminal.Cause(cause);

			return 1;
		}
	}

	private static void PrintFailure(Message failure)
	{
		Console.Error.WriteLine(Wording.Sentence(failure));

		MessageCode? hint = failure.Code switch
		{
			MessageCode.CommandFailed => MessageCode.UnexpectedFailureHint,
			MessageCode.SystemError => MessageCode.SystemErrorHint,
			_ => null,
		};

		if (hint is { } code)
			Console.Error.WriteLine(Wording.Sentence(code));
	}

	public static int Run(string[] arguments)
	{
		if (arguments.Length == 0)
			return InteractiveMenu.Run(pauseAtEnd: !Console.IsInputRedirected);

		switch (arguments[0])
		{
			case "-h" or "--help" or "help":
				PrintHelp();
				return 0;
			case "--version":
				Terminal.Line(Version);
				return 0;
		}

		var command = Find(arguments[0]);
		if (command is null)
		{
			WarnAboutPresets();
			Terminal.Error(Wording.Sentence(MessageCode.UnknownCommand, arguments[0]));
			PrintHelp();
			return 1;
		}

		var args = CommandArgs.Parse(arguments[1..], command.ValuedOptions);
		if (args.Flag("help"))
		{
			Terminal.Line($"ZZMI-Hub {command.Name} {command.Usage}");
			return 0;
		}

		if (!UseLanguage())
			return 1;

		if (command is not PresetsCommand)
			WarnAboutPresets();

		return Execute(command, args);
	}

	public static void WarnAboutPresets()
	{
		foreach (var problem in Catalog.Problems)
			Terminal.Warning(Language.Current.Sentence(problem));
	}

	public static int Execute(ICommand command, CommandArgs args)
	{
		if (command.KnownOptions is { } known && args.OptionsBeyond(known) is { Count: > 0 } unknown)
		{
			Terminal.Error(Wording.Sentence(MessageCode.UnknownOptions, command.Name, string.Join(", ", unknown)));
			return 1;
		}

		return command.Run(args);
	}

	private static bool UseLanguage()
	{
		var store = SettingsStore.Default;
		string? chosen;
		try
		{
			chosen = store.Read()?.Language;
		}
		catch (Exception exception) when (SettingsStore.IsReadFailure(exception))
		{
			Terminal.Error(Wording.Sentence(store.UnreadableMessage(exception)));
			return false;
		}

		var language = Language.Current = Languages.Load(AppFolders.Languages, chosen);
		if (language.Warning is not { } warning)
			return true;

		Terminal.Warning(language.Sentence(warning));
		foreach (var problem in language.Problems.Where(p => p != warning))
			Terminal.Warning($"  {language.Sentence(problem)}");

		return true;
	}

	private static List<ICommand> Build(ToolRegistry registry) =>
	[
		.. registry.Presets.Select(p => new ToolCommand(p.Id, p.Summary, registry.Resolve(p.Id), registry.DefaultsOf(p.Id))),
		.. registry.Listed.Select(t => new ToolCommand(t.Id, t.Summary, [t])),
		new RunCommand(registry),
		new ToolsCommand(registry),
		new AnalyzeCommand(),
		new SlotFixCheckCommand(),
		new RestoreCommand(),
		new GenerateDataCommand(),
		new ConvertDataCommand(),
		new PresetsCommand(),
		new MessagesCommand(),
		new LspCommand(),
	];

	public static ICommand? Find(string name) =>
		Commands.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

	public static void PrintHelp()
	{
		Terminal.Line($"ZZMI-Hub {Version} - toolbox for ZZMI mods");
		Terminal.Line();
		Terminal.Line("Usage: ZZMI-Hub <command> [path] [options]   (no arguments: interactive menu)");
		Terminal.Line();

		var width = Commands.Max(c => c.Name.Length) + 2;
		foreach (var command in Commands)
			Terminal.Line($"  {command.Name.PadRight(width)}{command.Summary}");

		Terminal.Line();
		Terminal.Line("Run `ZZMI-Hub <command> --help` for a command's options. Changed files keep their original as `.back` and `restore` puts them back.");
	}
}
