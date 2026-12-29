using ZZMI_Hub.Cli;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Data.Glow;
using ZZMI_Hub.Data.Glow.Checks;
using ZZMI_Hub.Data.Glow.Layouts;
using ZZMI_Hub.Host;
using ZZMI_Hub.Output;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Commands;

internal sealed class SlotFixCheckCommand : ICommand
{
	private static readonly (MessageCode Code, MessageCode Count)[] Kinds =
	[
		(MessageCode.GlowNameUnresolved, MessageCode.GlowCountUnresolved),
		(MessageCode.GlowTargetAmbiguous, MessageCode.GlowCountAmbiguous),
		(MessageCode.GlowBranchUnnamed, MessageCode.GlowCountUnnamed),
		(MessageCode.GlowBranchDead, MessageCode.GlowCountDead),
	];

	public string Name => "slotfix-check";

	public string Summary => "Check the glow name lines of SlotFix.ini against the code under them";

	public string Usage => "[SlotFix.ini | install folder] [--data <file>]";

	public IReadOnlyCollection<string> KnownOptions { get; } = ["data"];

	public IReadOnlySet<string> ValuedOptions { get; } = new HashSet<string>(["data"]);

	public int Run(CommandArgs args)
	{
		List<Finding> findings;
		try
		{
			var assets = AssetComponents.From(FixerDataSource.Load(args.Option("data")).Index.Database);
			findings = FileCheck.Run(Open(args.Path), assets);
		}
		catch (MessageException exception)
		{
			Terminal.Error(Language.Current.Sentence(exception.Payload));
			return 1;
		}

		return Report(findings);
	}

	private static IniDocument Open(string path)
	{
		if (!File.Exists(path) && !Directory.Exists(path))
			throw new MessageException(MessageCode.PathMissing, path);

		var ini = File.Exists(path) ? Load(path) : GlowLayoutFiles.Find(LoaderInstall.Find(path)).GetAwaiter().GetResult();

		return ini is not null && Parser.HasGlowSection(ini) ? ini : throw new MessageException(MessageCode.GlowSectionMissing, path);
	}

	private static IniDocument Load(string path)
	{
		try
		{
			return IniDocument.Load(path);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			throw new MessageException(Message.Of(MessageCode.CouldNotRead, path).Because(Message.From(exception)));
		}
	}

	private static int Report(List<Finding> findings)
	{
		foreach (var finding in findings)
			Terminal.Line($"  line {finding.Line}: {Language.Current.Sentence(finding.Message)}", ConsoleColor.Yellow);

		if (findings.Count == 0)
		{
			Terminal.Line(Wording.Sentence(MessageCode.NoFindings), ConsoleColor.Green);
			return 0;
		}

		var counts = Kinds.Select(kind => Language.Current.Format(Message.Of(kind.Count, findings.Count(f => f.Message.Code == kind.Code))));
		var summary = Wording.Sentence(MessageCode.FindingsFound, findings.Count, string.Join(", ", counts));
		Terminal.Line(summary, ConsoleColor.Yellow);
		return 1;
	}
}
