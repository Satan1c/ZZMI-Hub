using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Rules;

public sealed class SecondRunTests
{
	[Theory]
	[MemberData(nameof(ModCases.Under), CaseRule.SecondRun, MemberType = typeof(ModCases))]
	public void A_second_run_changes_nothing(string name)
	{
		using var mod = ModCase.Load(name).Install();
		mod.Run();
		var first = mod.Everything();

		mod.Run();

		FileSet.AssertEqual(first, mod.Everything());
	}
}
