using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using ZZMI_Hub.Gui.Desktop.Controls;
using ZZMI_Hub.Gui.Desktop.Views.Reports;
using ZZMI_Hub.Gui.ViewModels.Analysis.Code;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class ColouredTextTests
{
	private static (string? Text, bool Marked)[] Runs(TextBlock text, string mark) =>
		[.. text.Inlines!.OfType<Run>().Select(run => (run.Text, run.Classes.Contains(mark)))];

	[Fact]
	public Task Names_from_the_mod_stand_out_in_a_message() => HeadlessApp.Run(() =>
	{
		var text = new SpansText { Spans = [new TextSpan("Added ", false), new TextSpan("hash", true)] };

		Assert.Equal([("Added ", false), ("hash", true)], Runs(text, "inline-code"));

		return Task.CompletedTask;
	});

	[Fact]
	public Task The_place_where_a_name_was_cut_is_dimmed() => HeadlessApp.Run(() =>
	{
		var text = new MarkedText { Value = "Texture…Diffuse" };

		Assert.Equal([("Texture", false), ("…", true), ("Diffuse", false)], Runs(text, "dim"));

		return Task.CompletedTask;
	});

	[Fact]
	public Task Pointing_at_a_word_of_the_code_shows_its_tip() => HeadlessApp.Run(async () =>
	{
		var text = new CodeText { Spans = [new CodeSpan("if ", Role.Plain), new CodeSpan("$x", Role.Variable, () => "0 to 3")], LineTip = "line 4" };
		var shown = new TaskCompletionSource();
		text.PropertyChanged += (_, change) =>
		{
			if (change.Property == ToolTip.IsOpenProperty && ToolTip.GetIsOpen(text))
				shown.TrySetResult();
		};
		ToolTip.SetShowDelay(text, 0);
		var window = new Window { Width = 300, Height = 100, Content = text };
		window.Show();
		window.UpdateLayout();

		var word = text.TextLayout.HitTestTextRange(3, 2).Single();
		window.MouseMove(word.Center);
		await shown.Task.WaitAsync(TestContext.Current.CancellationToken);

		Assert.Equal("0 to 3", ToolTip.GetTip(text));
		window.Close();
	});
}
