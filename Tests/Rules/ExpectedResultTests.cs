using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Rules;

public sealed class ExpectedResultTests
{
	[Theory]
	[MemberData(nameof(ModCases.All), MemberType = typeof(ModCases))]
	public void A_run_gives_the_expected_files_and_messages(string name)
	{
		var modCase = ModCase.Load(name);
		using var mod = modCase.Install();

		var run = mod.Run();

		if (Regeneration.IsOn)
			modCase.WriteExpected(mod.Files());

		FileSet.AssertEqual(modCase.Expected(), mod.Files());
		Assert.True(modCase.Settings.ExitCode == run.ExitCode, $"Exit code {run.ExitCode}: {run.Errors}{run.Output}");

		var reported = RunReport.Read(run.Output);
		AssertMessages(modCase.Settings.Messages, reported);
		if (modCase.Settings.Report is { } report)
			Assert.Equal(report, reported.Select(m => m.Facts).Where(facts => facts.Length > 0));
	}

	private static void AssertMessages(IReadOnlyList<MessageCode> expected, List<ReportedMessage> reported)
	{
		Assert.Empty(expected.Except(reported.Select(m => m.Code)));

		var problems = reported.Where(m => m.Level >= ReportLevel.Warning).ToList();
		Assert.Empty(problems.Select(m => m.Code).Except(expected));
		Assert.Distinct(problems.Select(m => m.Entry));
	}
}
