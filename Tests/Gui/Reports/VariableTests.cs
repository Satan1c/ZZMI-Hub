using ZZMI_Hub.Gui.ViewModels.Analysis;
using ZZMI_Hub.Gui.ViewModels.Analysis.Variables;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Reports;

[Trait("Area", "Gui")]
public sealed class VariableTests
{
	[Fact]
	public void Variables_split_into_the_global_the_local_and_those_from_elsewhere()
	{
		var groups = Opened(
			SampleReports.Variable("$hat", VariableScope.Global, 1),
			SampleReports.Variable("$kept", VariableScope.Persist, 2),
			SampleReports.Variable("$temp", VariableScope.Local, 3),
			SampleReports.Variable("$lost", VariableScope.Unknown, 0)).VariableGroups;

		Assert.Equal(["$hat $kept", "$temp", "$lost"], groups.Select(g => string.Join(' ', g.Rows.Select(r => r.Name))));
	}

	[Theory]
	[InlineData("0-3, 7", "0", "1", "2", "3", "7")]
	[InlineData("0, 1", "0", "1")]
	[InlineData("-1-1", "-1", "0", "1")]
	[InlineData("0, 01, 02, 03", "0", "01", "02", "03")]
	[InlineData("0, 0.5, 1", "0", "0.5", "1")]
	public void Values_in_a_row_are_drawn_as_a_range(string shown, params string[] values) =>
		Assert.Equal(shown, Row(values).States);

	[Fact]
	public void Ranges_can_be_turned_off()
	{
		var report = new AnalysisViewModel(new ApiAnalysisReport { Mods = [Ini(SampleReports.Variable("$hat", VariableScope.Global, 1, "0", "1", "2"))] }, SampleReports.Root);
		var mod = report.Mods.Single();
		mod.IsExpanded = true;

		report.CompactValues = false;

		Assert.Equal("0, 1, 2", mod.Variables.Single().States);
	}

	[Fact]
	public void A_variable_says_where_it_comes_from()
	{
		var variable = SampleReports.Variable("$hat", VariableScope.Unknown, 0);

		Assert.Equal("line 4", new VariableViewModel(variable with { Line = 4 }).WhereFull);
		Assert.Equal("ZZMI core", new VariableViewModel(variable with { Zzmi = true }).WhereFull);
		Assert.Equal("Menu/menu.ini, line 7", new VariableViewModel(variable with { File = "Menu/menu.ini", FileLine = 7 }).WhereFull);
		Assert.Equal("not found", new VariableViewModel(variable).WhereFull);
	}

	[Fact]
	public void A_name_too_long_for_the_panel_keeps_its_ends_and_shows_whole_in_a_tip()
	{
		const string name = @"$\mods\vega\outfit\menu\selected_hat";
		var row = Opened(SampleReports.Variable(name, VariableScope.Global, 1)).Variables.Single();
		Assert.Null(row.NameTip);

		row.SetBudgets(new VariableBudgets(20, 20));

		Assert.InRange(row.DisplayName.Length, 2, 20);
		Assert.StartsWith(@"$\", row.DisplayName);
		Assert.EndsWith("hat", row.DisplayName);
		Assert.Equal(name, row.NameTip);
	}

	[Fact]
	public void A_narrow_panel_never_gives_the_columns_more_than_it_has()
	{
		var widest = new ColumnWidths(Scope: 6, States: 40, Name: 60, Where: 50);

		var budgets = VariableBudgets.For(80, widest);

		Assert.True(widest.Scope + budgets.States + budgets.Name + budgets.Where <= 80);
	}

	[Fact]
	public void A_wide_panel_shows_every_column_whole()
	{
		var budgets = VariableBudgets.For(300, new ColumnWidths(Scope: 6, States: 10, Name: 60, Where: 50));

		Assert.True(budgets is { Name: >= 60, Where: >= 50, States: >= 10 });
	}

	private static VariableViewModel Row(params string[] values) => new(SampleReports.Variable("$hat", VariableScope.Global, 1, values));

	private static ApiIniAnalysis Ini(params ApiVariable[] variables) => SampleReports.Ini("One") with { Variables = variables };

	private static IniAnalysisViewModel Opened(params ApiVariable[] variables) =>
		new(Ini(variables), SampleReports.Root) { IsExpanded = true };
}
