using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Rules;

public sealed class ToolOrderTests
{
	[Theory]
	[MemberData(nameof(ModCases.WithSeveralTools), MemberType = typeof(ModCases))]
	public void The_order_in_which_the_tools_are_chosen_does_not_matter(string name)
	{
		var modCase = ModCase.Load(name);
		using var chosen = modCase.Install();
		using var reversed = modCase.Install();

		chosen.Run();
		reversed.Run(modCase.Settings.Tools.Reverse());

		FileSet.AssertEqual(chosen.Files(), reversed.Files());
	}
}
