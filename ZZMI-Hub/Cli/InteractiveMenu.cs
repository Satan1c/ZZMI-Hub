using System.Diagnostics.CodeAnalysis;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Host;
using ZZMI_Hub.Output;

namespace ZZMI_Hub.Cli;

internal static class InteractiveMenu
{
	public static int Run(bool pauseAtEnd)
	{
		CommandLine.PrintHelp();
		CommandLine.WarnAboutPresets();
		Terminal.Line();

		var choice = Terminal.Ask("Command", ToolCatalog.DefaultPresetId);
		var command = CommandLine.Find(choice);
		if (command is null)
		{
			Terminal.Error(Wording.Sentence(MessageCode.UnknownCommand, choice));
			return Finish(1, pauseAtEnd);
		}

		var path = command.Name == "gen-data" ? null : Terminal.Ask("Mods folder", Directory.GetCurrentDirectory());
		var options = Terminal.Ask($"Options ({command.Usage})", "");

		var arguments = new List<string>();
		if (path is not null)
			arguments.Add(path);
		arguments.AddRange(options.Split(' ', StringSplitOptions.RemoveEmptyEntries));

		return Finish(CommandLine.Execute(command, CommandArgs.Parse(arguments, command.ValuedOptions)), pauseAtEnd);
	}

	private static int Finish(int exitCode, bool pauseAtEnd)
	{
		if (pauseAtEnd)
			WaitForKey();

		return exitCode;
	}

	[ExcludeFromCodeCoverage]
	private static void WaitForKey()
	{
		Terminal.Line();
		Terminal.Line(Wording.Sentence(MessageCode.PressAnyKey), ConsoleColor.DarkGray);
		Console.ReadKey(intercept: true);
	}
}
