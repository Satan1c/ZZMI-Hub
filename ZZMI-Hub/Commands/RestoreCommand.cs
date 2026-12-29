using ZZMI_Hub.Cli;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Host;
using ZZMI_Hub.Output;

namespace ZZMI_Hub.Commands;

internal sealed class RestoreCommand : ICommand
{
	public string Name => "restore";

	public string Summary => "Put back the originals (.back) of the files fixes changed in this folder, and remove files they added, unless those changed since; other .back files are left alone; a mod with a file that cannot be restored, for example because its .back is missing, is left as it is; other edits made after a fix are lost";

	public string Usage => "[path]";

	public IReadOnlyCollection<string> KnownOptions { get; } = [];

	public IReadOnlySet<string> ValuedOptions { get; } = new HashSet<string>();

	public int Run(CommandArgs args)
	{
		RestoreResult result;
		try
		{
			result = ToolRunner.Restore(args.Path);
		}
		catch (MessageException exception)
		{
			Terminal.Error(Wording.Sentence(exception.Payload));
			return 1;
		}

		var (root, restored) = (result.Root, result.Restored);
		foreach (var warning in result.Warnings())
			Terminal.Line(Wording.Sentence(warning), ConsoleColor.Yellow);

		if (result.FoundNothing)
		{
			Terminal.Line(Wording.Sentence(MessageCode.NothingToRestore, root), ConsoleColor.Yellow);
			return 0;
		}

		foreach (var path in restored)
			Terminal.Line($"  {Wording.Sentence(Described(path), Path.GetRelativePath(root, path))}");

		foreach (var message in result.Summary())
			Terminal.Line(Wording.Sentence(message), ConsoleColor.Green);

		return result.IsComplete ? 0 : 1;
	}

	private static MessageCode Described(string path) => File.Exists(path) ? MessageCode.FileRestored : MessageCode.FileRemoved;
}
