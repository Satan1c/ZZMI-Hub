using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Gui.ViewModels.Tools;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Tools;

[Trait("Area", "Gui")]
public sealed class BonePairTests
{
	private readonly MappingOptionViewModel _pairs = new(SampleCatalog.Option("pairs", ToolOptionKind.Mapping));

	[Fact]
	public void Typed_pairs_reach_the_run()
	{
		_pairs.Pairs[0].From = "12";
		Assert.False(_pairs.IsSet);

		_pairs.Pairs[0].To = "4";

		Assert.Equal("12=4", _pairs.Value);
	}

	[Theory]
	[InlineData("12:4, 13→5\n14\t6")]
	[InlineData("12=4 13=5 14=6")]
	public void Pasted_pairs_spread_over_rows(string pasted)
	{
		_pairs.Pairs[0].From = pasted;

		Assert.Equal("12=4, 13=5, 14=6", _pairs.Value);
	}

	[Fact]
	public void Letters_are_not_taken()
	{
		_pairs.Pairs[0].From = "x";

		Assert.Equal("", _pairs.Pairs[0].From);
	}

	[Fact]
	public void A_row_to_type_into_is_always_left()
	{
		_pairs.Reset("1=2, 3=4");

		_pairs.RemovePairCommand.Execute(_pairs.Pairs[0]);
		Assert.Equal("3=4", _pairs.Value);

		_pairs.RemovePairCommand.Execute(_pairs.Pairs[0]);
		Assert.Single(_pairs.Pairs);

		_pairs.Reset("1=2, 3=4");
		_pairs.ClearCommand.Execute(null);
		Assert.Single(_pairs.Pairs);
		Assert.False(_pairs.IsSet);
	}
}
