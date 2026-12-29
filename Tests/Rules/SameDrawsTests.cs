using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game.Evaluation;

namespace ZZMI_Hub.Tests.Rules;

public sealed class SameDrawsTests
{
	[Theory]
	[MemberData(nameof(ModCases.Under), CaseRule.SameDraws, MemberType = typeof(ModCases))]
	public void The_game_looks_the_same_but_for_the_stated_changes(string name)
	{
		var modCase = ModCase.Load(name);
		using var mod = modCase.Install();

		mod.Run();

		var changes = DrawChanges.Between(modCase.Input(), modCase.Settings.MadeFor, mod.Files());

		Assert.True(modCase.Settings.Changes.SequenceEqual(changes), $"What changes in the game:\n{string.Join('\n', changes)}");
	}
}
