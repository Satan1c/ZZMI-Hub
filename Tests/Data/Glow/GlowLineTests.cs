using ZZMI_Hub.Data.Glow.Layouts;

namespace ZZMI_Hub.Tests.Data.Glow;

[Trait("Area", "Data")]
public sealed class GlowLineTests
{
	[Fact]
	public void A_name_is_for_all_parts_of_a_component_or_with_a_letter_for_one()
	{
		var glow = GlowFile.Read("""
			; t7 gradient, t8 the weapon's
			; Nan Body HeadA
			if $a == 1
				ps-t7 = ref Resource\ZZMI\GlowGradient unless_null
				ps-t8 = ref Resource\ZZMI\WengineFx
			endif
			""");

		Assert.All([("Body", "A"), ("Body", "B"), ("Head", "A")], part => Assert.Equal("7:GlowGradient 8:WengineFx", glow.Slots("Nan", part.Item1, part.Item2)));
		Assert.Equal("", glow.Slots("Nan", "Head", "B"));
	}

	[Fact]
	public void One_line_can_name_several_characters()
	{
		var glow = GlowFile.Read(GlowFile.Branch("Nan BodyB, Wen Body", "WengineFx2"));

		Assert.Equal(("", "8:WengineFx2", "8:WengineFx2"), (glow.Slots("Nan", "Body", "A"), glow.Slots("Nan", "Body", "B"), glow.Slots("Wen", "Body", "A")));
	}

	[Fact]
	public void The_line_of_one_part_wins_over_that_of_its_component()
	{
		var glow = GlowFile.Read(GlowFile.Branch("Nan Body", "GlowMap") + GlowFile.Branch("Nan BodyA", "WengineFx"));

		Assert.Equal(("8:WengineFx", "8:GlowMap"), (glow.Slots("Nan", "Body", "A"), glow.Slots("Nan", "Body", "B")));
	}

	[Theory]
	[InlineData("Nan")]
	[InlineData("Nan body")]
	[InlineData("Nan BodyC")]
	[InlineData("Nan Cape")]
	[InlineData("Nan Body, Wen Hair")]
	[InlineData("Nan Body, Missing Body")]
	[InlineData("Odd BodyA")]
	[InlineData("Kit BodyA")]
	[InlineData("")]
	public void A_name_that_does_not_fit_the_game_exactly_is_reported_and_not_used(string name)
	{
		var glow = GlowFile.Read(GlowFile.Branch(name, "GlowMap"));

		Assert.Empty(glow.Layouts);
		Assert.Equal([new UnresolvedGlowName(name, 4)], glow.Unresolved);
	}

	[Fact]
	public void The_name_is_the_comment_right_above_the_branch()
	{
		var glow = GlowFile.Read("""
			; Wen Body

			if $a == 1
				ps-t8 = ref Resource\ZZMI\GlowMap
				; a note about the next
				; Nan Head
			elif $a == 2
				ps-t9 = ref Resource\ZZMI\GlowMap2
				; Nan Body
			else
				ps-t10 = ref Resource\ZZMI\GlowMap3
			endif
			""");

		Assert.Equal(("", "9:GlowMap2", "10:GlowMap3"), (glow.Slots("Wen", "Body", "A"), glow.Slots("Nan", "Head", "A"), glow.Slots("Nan", "Body", "A")));
	}

	[Fact]
	public void A_branch_inside_another_adds_to_it_and_replaces_its_slots()
	{
		var glow = GlowFile.Read("""
			; Nan Head
			if $a == 1
				ps-t7 = ref Resource\ZZMI\GlowGradient
				ps-t8 = ref Resource\ZZMI\GlowMap
				; Nan BodyA
				if $b == 1
					ps-t8 = ref Resource\ZZMI\WengineFx
					ps-t9 = ref Resource\ZZMI\GlowMap2
				endif
			endif
			""");

		Assert.Equal(("7:GlowGradient 8:GlowMap", "7:GlowGradient 8:WengineFx 9:GlowMap2"), (glow.Slots("Nan", "Head", "A"), glow.Slots("Nan", "Body", "A")));
	}

	[Theory]
	[InlineData("ps-t8 = ref Resource\\ZZMI\\GlowMap", "8:GlowMap")]
	[InlineData("ps-t14 = ref Resource\\ZZMI\\glowmap2 UNLESS_NULL", "14:GlowMap2")]
	[InlineData("ps-t8 = ref Resource\\ZZMI\\EmptyGlowMap", "")]
	[InlineData("ps-t8 = ref Resource\\ZZMI\\Diffuse", "")]
	[InlineData("ps-t8 = ref Resource\\Other\\GlowMap", "")]
	[InlineData("ps-t8 = ref Resource\\ZZMI\\GlowMap unless_null extra", "")]
	[InlineData("ps-t8 = Resource\\ZZMI\\GlowMap", "")]
	[InlineData("ps-t8 = ref", "")]
	[InlineData("ps-tx = ref Resource\\ZZMI\\GlowMap", "")]
	[InlineData("vs-t8 = ref Resource\\ZZMI\\GlowMap", "")]
	public void Only_a_line_that_reads_a_glow_slot_counts(string line, string slots) =>
		Assert.Equal(slots, GlowFile.Read($"; Nan Body\nif $a == 1\n\t{line}\nendif\n").Slots("Nan", "Body", "A"));

	[Fact]
	public void A_part_with_two_answers_gets_none()
	{
		var glow = GlowFile.Read(
			GlowFile.Branch("Nan Body", "GlowMap") + GlowFile.Branch("Nan Body", "WengineFx") + GlowFile.Branch("Nan Body", "GlowMap")
			+ GlowFile.Branch("Wen Body", "GlowMap") + GlowFile.Branch("Wen Body", "GlowMap"));

		Assert.Equal(("", "8:GlowMap"), (glow.Slots("Nan", "Body", "A"), glow.Slots("Wen", "Body", "A")));
	}

	[Fact]
	public void Other_sections_of_the_file_are_not_read()
	{
		var glow = GlowFile.Read("\n[CommandList.SlotFix.CharactersWeapons.Glow.Censor]\n" + GlowFile.Branch("Nan Body", "GlowMap"));

		Assert.Empty(glow.Layouts);
	}
}
