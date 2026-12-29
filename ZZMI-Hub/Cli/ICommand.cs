namespace ZZMI_Hub.Cli;

internal interface ICommand
{
	string Name { get; }

	string Summary { get; }

	string Usage { get; }

	IReadOnlyCollection<string>? KnownOptions { get; }

	IReadOnlySet<string> ValuedOptions { get; }

	int Run(CommandArgs args);
}
