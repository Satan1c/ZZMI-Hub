using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class LongChainTests
{
	private const int Links = 5_000;
	private const int StackKilobytes = 512;

	public static readonly TheoryData<string, string> Calls = new()
	{
		{ "SlotFix/a-check-goes-when-a-list-sets-the-textures", "TextureOverrideBodyA" },
		{ "SlotFix/a-part-stays-flat-where-settextures-does-not-run", "TextureOverrideHairA" },
		{ "SlotFix/a-plain-swap-reaches-every-branch", "TextureOverrideHairA" },
		{ "SlotFix/textures-go-under-the-condition-a-part-is-drawn-in", "TextureOverrideBodyA" },
		{ "Lod/buffers-that-cannot-be-changed-are-reported", "TextureOverrideBodyBlend" },
		{ "Lod/copies-of-an-earlier-run-move-to-the-inis-of-their-levels", "TextureOverrideHairA" },
		{ "Format/a-list-that-also-hides-something-else-keeps-its-skip", "TextureOverrideNovaHairA" },
	};

	[Theory]
	[MemberData(nameof(Calls))]
	public void A_long_chain_of_calls_is_treated_like_a_short_one(string name, string section) =>
		AssertLongLikeShort(name, (chain, files) => chain.InsertCalls(files, section));

	[Theory]
	[InlineData("Format/a-byte-stride-follows-the-buffer-that-is-copied", "TextureOverrideNovaHairBlend")]
	[InlineData("Format/buffers-are-named-after-the-part-that-owns-them", "TextureOverride_IB_1a000000_300")]
	public void A_long_chain_of_copies_is_treated_like_a_short_one(string name, string section) =>
		AssertLongLikeShort(name, (chain, files) => chain.InsertCopies(files, section));

	[Theory]
	[MemberData(nameof(Calls))]
	public void Lists_that_run_each_other_are_treated_like_a_chain(string name, string section) =>
		AssertSameResult(name, files => new LongChain(1).InsertCalls(files, section), files => new LongChain(2, isClosed: true).InsertCalls(files, section));

	private static void AssertLongLikeShort(string name, Func<LongChain, FileSet, FileSet> insert)
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows takes the size of the stack from the program file, so the test cannot make it small.");

		AssertSameResult(name, files => insert(new LongChain(1), files), files => insert(new LongChain(Links), files));
	}

	private static void AssertSameResult(string name, Func<FileSet, FileSet> expected, Func<FileSet, FileSet> actual) =>
		FileSet.AssertEqual(Repair(name, expected), Repair(name, actual));

	private static FileSet Repair(string name, Func<FileSet, FileSet> insert)
	{
		var modCase = ModCase.Load(name);
		using var mod = modCase.Install();
		insert(modCase.Input()).Write(mod.PathOf(""));

		var run = mod.RunIn(new HubProcess { StackKilobytes = StackKilobytes });
		Assert.Equal(modCase.Settings.ExitCode, run.ExitCode);

		return LongChain.Remove(mod.Files());
	}
}
