using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Rules;

public sealed class RestoreTests
{
	[Theory]
	[MemberData(nameof(ModCases.Under), CaseRule.Restore, MemberType = typeof(ModCases))]
	public void Restore_brings_back_the_original_files(string name)
	{
		var modCase = ModCase.Load(name);
		using var mod = modCase.Install();
		mod.Run();

		mod.Restore();

		FileSet.AssertEqual(modCase.Input(), mod.Everything());
	}
}
