using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes.Install;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Themes;

[Trait("Area", "Themes")]
public sealed class ThemePackageTests : IDisposable
{
	private const string Night = "night";
	private const string Package = "night.zip";
	private const string Old = "#111111";
	private const string New = "#222222";
	private const int MostFiles = 512;
	private const int TooManyBytes = 65 * 1024 * 1024;

	private readonly ThemeFolder _folder = new();

	public void Dispose() => _folder.Dispose();

	private static readonly (string Name, string Text) Manifest = ThemeText.Manifest(Night, "", ThemeText.Colors(New));

	private Theme Install(byte[] zip) => ThemePackage.Install(new MemoryStream(zip), Package, _folder.Root);

	private Theme Install(params (string Name, string Text)[] files) => Install(Zip.Of(files));

	private Message Refusal(byte[] zip) => Assert.Throws<MessageException>(() => Install(zip)).Payload;

	private void AssertOldCopyIsKept()
	{
		Assert.Equal([Night], Directory.EnumerateDirectories(_folder.Root).Select(Path.GetFileName));
		Assert.Equal(Old, _folder[Night].Text("colors.act"));
	}

	[Theory]
	[InlineData("")]
	[InlineData("Night-1.2/")]
	public void A_zip_holds_the_theme_at_its_top_or_in_one_folder(string root)
	{
		var theme = Install((root + Manifest.Name, Manifest.Text), (root + "colors.json", ThemeText.Act(New)), (root + "art/a.png", "png"));

		Assert.Equal((_folder.PathOf(Night), New), (theme.Folder, theme.Text("colors.act")));
		Assert.True(File.Exists(_folder.PathOf(Night, "art", "a.png")));
	}

	[Fact]
	public void Files_beside_the_themes_folder_in_the_zip_are_left_out()
	{
		Install(("Night/" + Manifest.Name, Manifest.Text), ("Night/colors.json", ThemeText.Act(New)), ("notes/c.txt", "x"));

		Assert.Equal(["colors.json", "manifest.json"], Directory.EnumerateFileSystemEntries(_folder.PathOf(Night)).Select(Path.GetFileName).Order());
	}

	[Fact]
	public void A_newer_copy_replaces_the_installed_one_whole()
	{
		_folder.Add(Night, ThemeText.Colors(Old), ("stale.txt", "x"));

		Install(Manifest, ThemeText.Colors(New));

		Assert.Equal(New, _folder[Night].Text("colors.act"));
		Assert.False(File.Exists(_folder.PathOf(Night, "stale.txt")));
		Assert.Equal([Night], Directory.EnumerateDirectories(_folder.Root).Select(Path.GetFileName));
	}

	[Fact]
	public void What_an_interrupted_install_left_does_not_end_up_in_the_theme()
	{
		_folder.Write("night.installing", ("stale.txt", "x"));

		Install(Manifest, ThemeText.Colors(New));

		Assert.False(File.Exists(_folder.PathOf(Night, "stale.txt")));
		Assert.False(Directory.Exists(_folder.PathOf("night.installing")));
	}

	[Fact]
	public void A_copy_set_aside_by_an_interrupted_install_stays_while_it_is_the_only_one()
	{
		_folder.Write("night.replaced", ("mine.txt", "x"));

		Install(Manifest, ThemeText.Colors(New));
		var kept = File.Exists(_folder.PathOf("night.replaced", "mine.txt"));
		Install(Manifest, ThemeText.Colors(New));

		Assert.Equal((true, false), (kept, Directory.Exists(_folder.PathOf("night.replaced"))));
	}

	[Theory]
	[InlineData("manifest.json", """{ "format": 1, "id": "Bad Id" }""", MessageCode.ThemeIdInvalid)]
	[InlineData("manifest.json", """{ "format": 1, "id": "../night" }""", MessageCode.ThemeIdInvalid)]
	[InlineData("manifest.json", """{ "format": 1, "id": "plain" }""", MessageCode.ThemeIdInvalid)]
	[InlineData("manifest.json", """{ "format": 2, "id": "night" }""", MessageCode.FormatTooNew)]
	[InlineData("manifest.json", """{ "format": 0, "id": "night" }""", MessageCode.FormatTooOld)]
	[InlineData("manifest.json", "{ nope", MessageCode.NotValid)]
	[InlineData("a/b/manifest.json", """{ "format": 1, "id": "night" }""", MessageCode.PathMissing)]
	[InlineData("readme.txt", "", MessageCode.PathMissing)]
	public void A_zip_without_a_usable_theme_is_refused(string name, string text, MessageCode reason)
	{
		_folder.Add(Night, ThemeText.Colors(Old));

		Assert.Equal(reason, Refusal(Zip.Of((name, text))).Code);
		AssertOldCopyIsKept();
	}

	[Fact]
	public void A_file_that_is_no_zip_is_refused() =>
		Assert.Equal(MessageCode.ThemeNotAZip, Refusal("not a zip"u8.ToArray()).Code);

	[Theory]
	[InlineData("../../escape.txt")]
	[InlineData("../night.txt")]
	public void Nothing_is_written_outside_the_theme(string name)
	{
		_folder.Add(Night, ThemeText.Colors(Old));

		Assert.Equal(Message.Of(MessageCode.ThemeFileOutside, name), Refusal(Zip.Of(Manifest, (name, "x"))));
		Assert.Empty(Directory.EnumerateFiles(_folder.Outside, "*.txt", SearchOption.AllDirectories));
		AssertOldCopyIsKept();
	}

	[Fact]
	public void A_zip_with_too_many_files_is_refused()
	{
		var files = Enumerable.Range(0, MostFiles).Select(i => ($"{i}.txt", ""));

		Assert.Equal(MessageCode.TooManyFiles, Refusal(Zip.Of([Manifest, .. files])).Code);
	}

	[Fact]
	public void A_zip_that_unpacks_to_too_much_is_refused() =>
		Assert.Equal(MessageCode.TooLarge, Refusal(ZipSizes.Claim(Zip.Of(Manifest, ("big.bin", "x")), "big.bin", TooManyBytes)).Code);

	[Fact]
	public void A_file_larger_than_the_zip_says_does_not_get_installed()
	{
		_folder.Add(Night, ThemeText.Colors(Old));
		var lying = ZipSizes.Claim(Zip.Of(Manifest, ("big.bin", new string('x', 100_000))), "big.bin", 10);

		Assert.Throws<InvalidDataException>(() => Install(lying));
		AssertOldCopyIsKept();
	}

	[Fact]
	public void A_zip_whose_second_manifest_is_no_theme_keeps_the_old_copy()
	{
		_folder.Add(Night, ThemeText.Colors(Old));

		Assert.Equal(MessageCode.NotValid, Refusal(Zip.Of(Manifest, (Manifest.Name, "{ nope"))).Code);
		AssertOldCopyIsKept();
	}
}
