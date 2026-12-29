using ZZMI_Hub.Gui.ViewModels.Analysis;
using ZZMI_Hub.Gui.ViewModels.Analysis.Code;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Reports;

[Trait("Area", "Gui")]
public sealed class CodeTests : IDisposable
{
	private readonly Hub _hub = new();

	public void Dispose() => _hub.Dispose();

	[Fact]
	public async Task The_code_of_an_override_reads_like_the_ini()
	{
		var hair = await Opened("""
			[Constants]
			global persist $x = 0

			[TextureOverrideHair]
			hash = 476a3837
			match_first_index = 0
			handling = skip
			vb1 = ResourceHairTexcoord
			if $x == 1
				; Hair
				drawindexed = 300, 0, 2
			endif
			run = CommandListHair

			[CommandListHair]
			ib = ResourceHairIB
			draw = 40, 5
			drawindexed = auto
			""");

		Assert.Equal(
			[
				"[TextureOverrideHair]",
				"\thash = 476a3837",
				"\tmatch_first_index = 0",
				"\thandling = skip",
				"\tvb1 = ResourceHairTexcoord",
				"\t; when $x == 1",
				"\t\tDrawIndexed = 300, 0, 2  ; Hair",
				"\t; from CommandListHair",
				"\t\tib = ResourceHairIB",
				"\t\tDraw = 40, 5",
				"\t\tDrawIndexed = auto",
			],
			Text(hair.Overrides[0]));
	}

	[Fact]
	public async Task A_variable_in_the_code_tells_its_values()
	{
		var mod = await Opened("""
			[Constants]
			global persist $x = 0

			[KeySwap]
			key = VK_UP
			type = cycle
			$x = 0, 1, 2, 3

			[TextureOverrideHair]
			hash = 476a3837
			if $x == 1
				vb1 = ResourceHair
			endif
			""");

		var variable = mod.Overrides[0].Lines.SelectMany(l => l.Spans).First(s => s.Role == Role.Variable);
		Assert.Equal("$x", variable.Text);
		Assert.Contains("0-3", variable.Tip!());
	}

	[Fact]
	public async Task A_buffer_without_its_file_is_an_error_on_the_line_that_uses_it()
	{
		var mod = await Opened("""
			[TextureOverrideHair]
			hash = 476a3837
			vb1 = ResourceHair

			[ResourceHair]
			type = Buffer
			stride = 8
			filename = Hair.buf
			""");

		var line = Assert.Single(mod.Overrides[0].Lines, l => l.IsError);
		Assert.Equal(3, line.Number);
	}

	[Fact]
	public async Task Opening_a_mod_that_names_things_twice_does_not_fail()
	{
		var mod = await Opened("""
			[Constants]
			global $x = 0
			global $X = 1

			[TextureOverrideHair]
			hash = 476a3837
			local $x = 1
			vb1 = ResourceHair
			if $x == 1
				vb2 = resourcehair
			endif

			[ResourceHair]
			filename = a.buf

			[resourcehair]
			filename = b.buf
			""");

		Assert.NotEmpty(mod.Overrides);
	}

	private async Task<IniAnalysisViewModel> Opened(string ini)
	{
		SampleMod.Write(Path.Combine(_hub.Mods, "Hair"), ini);
		await _hub.Choose(_hub.Mods);
		await _hub.Model.AnalyzeCommand.ExecuteAsync(null);
		var mod = Assert.Single(_hub.Model.Analysis!.Mods);

		mod.IsExpanded = true;
		return mod;
	}

	private static IEnumerable<string> Text(OverrideViewModel item) => item.Lines.Select(l => string.Concat(l.Spans.Select(s => s.Text)));
}
