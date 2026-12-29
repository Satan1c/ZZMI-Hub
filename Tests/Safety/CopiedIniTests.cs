using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class CopiedIniTests
{
	private static readonly byte[] Bytes =
	[
		0xEF, 0xBB, 0xBF,
		.. "namespace=Mod\r\n\r\n ; a comment of "u8, 0xFF,
		.. "\r\n[CommandListBody] ; a header comment\r\n if  $a==1\r\n    x=1\r\n  else if $a == 2\r\n\ty = 2\r\n endif\r\nno entry"u8,
	];

	[Fact]
	public void A_copy_of_an_ini_is_written_with_the_same_bytes()
	{
		var copy = IniDocument.FromBytes(Bytes, "mod.ini").Copy();

		Assert.Equal(Bytes, copy.ToBytes());
	}

	[Fact]
	public void Edits_of_a_copy_leave_the_original_as_it_was()
	{
		var original = IniDocument.FromBytes(Bytes, "mod.ini");

		EditEverywhere(original.Copy());

		Assert.Equal(Bytes, original.ToBytes());
	}

	[Fact]
	public void Edits_of_the_original_leave_a_copy_as_it_was()
	{
		var original = IniDocument.FromBytes(Bytes, "mod.ini");
		var copy = original.Copy();

		EditEverywhere(original);

		Assert.Equal(Bytes, copy.ToBytes());
	}

	[Fact]
	public void A_copy_for_a_preview_has_the_line_numbers_of_the_edited_text()
	{
		var original = IniDocument.FromBytes(Bytes, "mod.ini");
		EditEverywhere(original);

		var copy = original.CopyForPreview();

		Assert.Equal(LineNumbers(IniDocument.Parse(original.ToText())), LineNumbers(copy));
	}

	private static List<int> LineNumbers(IniDocument ini) =>
		[.. ini.Sections.SelectMany(section => section.Body.Where(node => node is not IniBlank).Select(node => node.Line).Prepend(section.Line))];

	private static void EditEverywhere(IniDocument ini)
	{
		ini.Preamble.OfType<IniEntry>().Single().Value = "Changed";
		ini.Sections[0].HeaderSuffix = " ; changed";

		var conditional = ini.Sections[0].Body.OfType<IniConditional>().Single();
		conditional.Branches[0].Body.OfType<IniEntry>().Single().Value = "3";
		conditional.Branches[1].Condition = "$a == 3";
		conditional.Branches[1].Body.Clear();

		ini.Sections.Add(new IniSection("CommandListNew"));
	}
}
