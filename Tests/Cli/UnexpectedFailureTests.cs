using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class UnexpectedFailureTests
{
	private const string Trace = "   at ";

	private static readonly string ReportIt = Language.English.Sentence(Message.Of(MessageCode.UnexpectedFailureHint));
	private static readonly string CheckTheDisk = Language.English.Sentence(Message.Of(MessageCode.SystemErrorHint));

	public static TheoryData<Exception> SystemErrors => [new IOException("disk full"), new UnauthorizedAccessException("access denied")];

	[Fact]
	public void A_failure_is_a_sentence_on_the_error_stream()
	{
		var run = Fail([]);

		Assert.Equal(1, run.ExitCode);
		Assert.Empty(run.Output);
		Assert.Contains(CheckTheDisk, run.Errors);
		Assert.DoesNotContain("ZZMI_HUB_DEBUG", run.Errors);
		Assert.DoesNotContain(Trace, run.Errors);
	}

	[Fact]
	public void An_unexpected_failure_asks_for_a_report()
	{
		var run = HubProgram.RunFailing(new InvalidOperationException("bad state"));

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(ReportIt, run.Errors);
		Assert.DoesNotContain(CheckTheDisk, run.Errors);
	}

	[Theory]
	[MemberData(nameof(SystemErrors), DisableDiscoveryEnumeration = true)]
	public void An_error_of_the_disk_or_of_access_says_what_to_check(Exception failure)
	{
		var run = HubProgram.RunFailing(failure);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(failure.Message, run.Errors);
		Assert.Contains(CheckTheDisk, run.Errors);
		Assert.DoesNotContain(ReportIt, run.Errors);
	}

	[Fact]
	public void A_failure_with_its_own_text_gets_no_hint()
	{
		var run = HubProgram.RunFailing(new MessageException(MessageCode.NothingToRestore, "mods"));

		Assert.Equal(Language.English.Sentence(Message.Of(MessageCode.NothingToRestore, "mods")), run.Errors.Trim());
	}

	[Fact]
	public void The_whole_failure_is_shown_on_request()
	{
		var run = Fail(new() { ["ZZMI_HUB_DEBUG"] = "1" });

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(Trace, run.Errors);
	}

	private static RunOutcome Fail(Dictionary<string, string> variables)
	{
		using var home = new TempFolder();
		File.WriteAllText(Path.Combine(home.Path, "presets"), "");

		return new HubProcess { Home = home.Path, Variables = variables }.Run("presets", "save", "mine", "hash");
	}
}
