using ZZMI_Hub.Cli;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Output;

namespace ZZMI_Hub.Commands;

internal sealed class ConvertDataCommand : ICommand
{
	public string Name => "convert-data";

	public string Summary => "Convert fixer data between binary (.bin) and JSON (.json)";

	public string Usage => "<input> <output>";

	public IReadOnlyCollection<string> KnownOptions { get; } = [];

	public IReadOnlySet<string> ValuedOptions { get; } = new HashSet<string>();

	public int Run(CommandArgs args)
	{
		if (args.Positional.Count != 2)
		{
			Terminal.Error($"Usage: ZZMI-Hub {Name} {Usage}");
			return 1;
		}

		try
		{
			FixerDataStore.Load(args.Positional[0]).Save(args.Positional[1]);
		}
		catch (Exception exception) when (exception is MessageException or IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
		{
			Terminal.Error(Wording.Sentence(Message.Of(MessageCode.CouldNotConvert, args.Positional[0]).Because(Message.From(exception))));
			return 1;
		}

		Terminal.Line($"{args.Positional[0]} → {args.Positional[1]}", ConsoleColor.Green);
		return 0;
	}
}
