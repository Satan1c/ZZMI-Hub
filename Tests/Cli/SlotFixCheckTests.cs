using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class SlotFixCheckTests : IDisposable
{
	private const string Header = "namespace = SlotFix\n\n[CommandList.SlotFix.CharactersWeapons.Glow]\n";

	private readonly OutdatedMods _install = new();

	public void Dispose() => _install.Dispose();

	[Fact]
	public void Glow_lines_that_fit_the_game_pass()
	{
		var run = Check(Path.Combine(_install.Install, "SlotFix.ini"));

		Assert.Equal(0, run.ExitCode);
		Assert.DoesNotContain("  line ", run.Output);
	}

	[Fact]
	public void The_file_is_found_in_the_installation_around_a_folder()
	{
		File.AppendAllText(Path.Combine(_install.Install, "SlotFix.ini"), "; Nobody Body\nif $part == 9\n\tps-t7 = ref Resource\\ZZMI\\GlowMap unless_null\nendif\n");

		var run = Check(_install.Folder);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains("Nobody", run.Output);
	}

	[Theory]
	[InlineData("; Nobody Body", "ps-t7 = ref Resource\\ZZMI\\GlowMap unless_null", 4)]
	[InlineData("; Nova Sleeve", "ps-t7 = ref Resource\\ZZMI\\GlowMap unless_null", 4)]
	[InlineData("", "ps-t7 = ref Resource\\ZZMI\\GlowMap unless_null", 5)]
	public void A_glow_line_without_a_part_of_the_game_is_named(string comment, string line, int at)
	{
		var file = Path.Combine(_install.Install, "own.ini");
		File.WriteAllText(file, $"{Header}{comment}\nif $part == 1\n\t{line}\nendif\n");

		var run = Check(file);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains($"line {at}:", run.Output);
	}

	[Theory]
	[InlineData("line 4:", "; Nova Body", "if $a == 1", "{glow}", "endif", "; Nova Body", "if $a == 2", "ps-t8 = ref Resource\\ZZMI\\GlowMap", "endif")]
	[InlineData("line 7:", "; Nova Body", "if $a == 1", "{glow}", "elif $a == 2", "{glow}", "endif")]
	[InlineData("line 7:", "; Nova Body", "if $a == 1", "{glow}", "if $b == 1", "{glow}", "endif", "endif")]
	[InlineData("line 8:", "if $a == 1", "x = 1", "elif $a == 2", "x = 1", "elif  $a  ==  1", "x = 1", "endif")]
	[InlineData("line 6: line 9:", "if $a == 1", "x = 1", "elif $a == 1", "x = 1", "endif", "; Nobody Body", "if $a == 2", "{glow}", "endif")]
	[InlineData("", "if $a == 1", "x = 1", "endif", "if $a == 1", "x = 1", "endif")]
	public void Lines_that_contradict_each_other_or_do_nothing_are_named(string expected, params string[] lines)
	{
		var file = Path.Combine(_install.Install, "own.ini");
		File.WriteAllText(file, Header + string.Join('\n', lines).Replace("{glow}", "ps-t7 = ref Resource\\ZZMI\\GlowMap") + "\n");

		var run = Check(file);

		Assert.Equal(expected.Length > 0 ? 1 : 0, run.ExitCode);
		Assert.Equal(expected, string.Join(' ', run.Output.Split('\n').Where(line => line.StartsWith("  line ")).Select(line => line.Trim()[..7])));
	}

	[Fact]
	public void A_file_that_is_not_slotfix_fails() => Assert.Equal(1, Check(Path.Combine(_install.Install, "ZZMI.ini")).ExitCode);

	[Fact]
	public void A_path_that_is_not_there_is_named()
	{
		var missing = Path.Combine(_install.Install, "missing.ini");

		var run = Check(missing);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(missing, run.Output);
	}

	[Fact]
	public void Without_data_there_is_nothing_to_check_against() =>
		Assert.Equal(1, HubProgram.Run("slotfix-check", _install.Install, "--data", _install.PathOf("missing.bin")).ExitCode);

	private RunOutcome Check(string path) => HubProgram.Run("slotfix-check", path, "--data", _install.Data);
}
