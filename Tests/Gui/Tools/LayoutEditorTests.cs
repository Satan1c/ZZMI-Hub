using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Gui.ViewModels.Tools;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Tools;

[Trait("Area", "Gui")]
public sealed class LayoutEditorTests
{
	[Fact]
	public void Rows_are_packed_one_after_the_other()
	{
		var layout = Editor("COLOR0:R8G8B8A8_UNORM, TEXCOORD0:R16G16_FLOAT, TEXCOORD1:R32G32_FLOAT");

		Assert.Equal([0, 4, 8], layout.Elements.Select(e => e.Offset));
		Assert.Equal(16, layout.Stride);
	}

	[Fact]
	public void An_edited_format_moves_what_follows()
	{
		var layout = Editor("COLOR0:R8G8B8A8_UNORM, TEXCOORD0:R16G16_FLOAT");

		layout.Elements[0].Format = "R32G32_FLOAT";

		Assert.Equal("COLOR0:R32G32_FLOAT, TEXCOORD0:R16G16_FLOAT", layout.Value);
		Assert.Equal((8, 12), (layout.Elements[1].Offset, layout.Stride));
	}

	[Theory]
	[InlineData("BLENDINDICES0:R8_UINT", "Stride 1 byte")]
	[InlineData("BLENDINDICES0:R8G8_UINT", "Stride 2 bytes")]
	public void The_stride_is_counted_in_bytes(string layout, string expected) =>
		Assert.Equal(expected, Editor(layout).StrideLabel);

	[Fact]
	public void Repeated_semantics_are_numbered_in_order()
	{
		var layout = Editor("COLOR0:R8G8B8A8_UNORM, TEXCOORD0:R16G16_FLOAT");

		layout.AddElementCommand.Execute(null);
		layout.Elements[0].Semantic = "TEXCOORD";

		Assert.Equal([0, 1, 2], layout.Elements.Select(e => e.Index));
	}

	[Fact]
	public void A_row_with_an_unknown_format_keeps_the_layout_out_of_the_run_until_it_is_removed()
	{
		var layout = Editor("COLOR0:R8G8B8A8_UNORM, TEXCOORD0:R16G16_FLOAT");

		layout.Elements[1].Format = "R5G6B5";
		Assert.False(layout.IsSet);

		layout.RemoveElementCommand.Execute(layout.Elements[1]);
		Assert.Equal("COLOR0:R8G8B8A8_UNORM", layout.Value);
		Assert.True(layout.IsSet);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("nonsense")]
	public void Without_a_usable_layout_the_editor_is_empty(string? value)
	{
		var layout = Editor(value);

		Assert.Empty(layout.Elements);
		Assert.False(layout.IsSet);
	}

	private static LayoutOptionViewModel Editor(string? value) =>
		new(SampleCatalog.Option("layout", ToolOptionKind.Layout) with { Default = value });
}
