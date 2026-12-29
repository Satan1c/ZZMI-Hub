using System.Text;
using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class DisabledVariantTests
{
	private const string Texcoord = "Texcoord/a-buffer-a-disabled-ini-names-is-copied";
	private const string TexcoordVariant = "DISABLED Short Hair.ini";
	private const string EnabledTexcoordVariant = "Short Hair.ini";
	private const string Broken = "DISABLED Broken.ini";

	[Theory]
	[InlineData(Texcoord, "Hair.ini", TexcoordVariant, EnabledTexcoordVariant)]
	[InlineData("Blend/a-buffer-a-disabled-ini-names-is-copied-for-all-its-readers", "Clothes.ini", "DISABLED Night", "Night")]
	[InlineData("Split/buffers-a-disabled-ini-names-are-copied", "Mod.ini", "DISABLED Other.ini", "Other.ini")]
	public void A_variant_that_is_enabled_later_is_updated_like_one_that_was_never_disabled(string name, string active, string disabled, string enabled)
	{
		using var mod = ModCase.Load(name).Install();
		mod.Run();
		Directory.Move(mod.PathOf(disabled), mod.PathOf(enabled));
		var expected = mod.Files().With(UpdatedAlone(name, active, disabled, enabled));

		mod.Run();
		FileSet.AssertEqual(expected, mod.Files());

		mod.Run();
		FileSet.AssertEqual(expected, mod.Files());
	}

	[Fact]
	public void Restore_after_the_variant_was_enabled_brings_back_every_buffer()
	{
		var modCase = ModCase.Load(Texcoord);
		using var mod = modCase.Install();
		mod.Run();
		Directory.Move(mod.PathOf(TexcoordVariant), mod.PathOf(EnabledTexcoordVariant));
		mod.Run();

		mod.Restore();

		Directory.Move(mod.PathOf(EnabledTexcoordVariant), mod.PathOf(TexcoordVariant));
		FileSet.AssertEqual(modCase.Input(), mod.Everything());
	}

	[Theory]
	[InlineData("[ResourceHair]\nfilename = Hair\0Texcoord.buf\n")]
	[InlineData(null)]
	public void A_disabled_ini_that_cannot_be_read_does_not_stop_the_run(string? text)
	{
		var modCase = ModCase.Load(Texcoord);
		using var mod = modCase.Install();
		File.WriteAllText(mod.PathOf(Broken), text ?? NestedTooDeep());

		var run = mod.Run();

		Assert.Equal(0, run.ExitCode);
		FileSet.AssertEqual(modCase.Expected(), mod.Files().Without(path => path == Broken));
	}

	[Fact]
	public void A_disabled_ini_in_UTF_16_counts_too()
	{
		var modCase = ModCase.Load(Texcoord);
		using var mod = modCase.Install();
		var variant = mod.PathOf(TexcoordVariant);
		File.WriteAllText(variant, File.ReadAllText(variant), Encoding.Unicode);

		mod.Run();

		FileSet.AssertEqual(modCase.Expected().Without(IsVariant), mod.Files().Without(IsVariant));
	}

	private static bool IsVariant(string path) => path == TexcoordVariant;

	private static string NestedTooDeep() => "[CommandListDeep]\n" + string.Concat(Enumerable.Repeat("if $a == 1\n", 1000));

	private static FileSet UpdatedAlone(string name, string active, string disabled, string enabled)
	{
		using var mod = ModCase.Load(name).Install();
		File.Delete(mod.PathOf(active));
		Directory.Move(mod.PathOf(disabled), mod.PathOf(enabled));
		var before = mod.Files();

		mod.Run();

		return mod.Files().ChangedFrom(before);
	}
}
