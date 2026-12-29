using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Rules;

public sealed class DryRunTests
{
	[Theory]
	[MemberData(nameof(ModCases.Under), CaseRule.DryRun, MemberType = typeof(ModCases))]
	public void A_dry_run_writes_nothing(string name)
	{
		var modCase = ModCase.Load(name);
		using var mod = modCase.Install();

		mod.Run("--dry-run");

		FileSet.AssertEqual(modCase.Input(), mod.Everything());
	}
}
