using System.Buffers.Binary;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;
using ZZMI_Hub.Tools.BlendRemapper;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed partial class ManualConversionTests
{
	private const int BlendStride = 32;

	[Fact]
	public void Bones_are_renumbered_by_the_map_and_the_others_keep_their_number()
	{
		using var mods = Mod(BlendStride, [.. BlendVertex(0, 12, 13, 7), .. BlendVertex(13, 1, 2, 3)]);

		var run = HubProgram.Run("blend", mods.Folder, "--manual", "--resource", "ResourceBuffer", "--map", "12=4, 13=5");

		Assert.Equal(0, run.ExitCode);
		Assert.Equal([.. BlendVertex(0, 4, 5, 7), .. BlendVertex(5, 1, 2, 3)], Buffer(mods));
	}

	[Fact]
	public void The_bones_of_another_blend_layout_can_be_renumbered()
	{
		using var mods = Mod(4, [0, 12, 13, 7]);

		HubProgram.Run("blend", mods.Folder, "--manual", "--resource", "ResourceBuffer", "--map", "12=4", "--layout", "BLENDINDICES0:R8G8B8A8_UINT");

		Assert.Equal([0, 4, 13, 7], Buffer(mods));
	}

	[Fact]
	public void A_buffer_with_another_stride_than_the_layout_stays_as_it_is()
	{
		using var mods = Mod(20, new byte[40]);
		var before = mods.Files();

		HubProgram.Run("blend", mods.Folder, "--manual", "--resource", "ResourceBuffer", "--map", "0=4");

		FileSet.AssertEqual(before, mods.Files());
	}

	[Fact]
	public void A_buffer_that_an_earlier_step_changed_is_read_again()
	{
		using var mods = Mod(4, [0, 1, 2, 3]);
		var layout = LayoutSpec.Parse("BLENDINDICES0:R8G8B8A8_UINT");

		new StepRun(mods)
			.ThenAll(new BoneRemapStep("ResourceBuffer", BoneMap.Parse("1=2, 2=1"), layout).Apply)
			.ThenAll(new BoneRemapStep("ResourceBuffer", BoneMap.Parse("2=7"), layout).Apply)
			.Commit();

		Assert.Equal([0, 7, 1, 3], Buffer(mods));
	}

	[Theory]
	[InlineData("texcoord", "--manual")]
	[InlineData("layout")]
	public void A_buffer_is_converted_from_one_layout_to_another(string tool, params string[] options)
	{
		using var mods = Mod(8, [1, 2, 3, 4, 5, 6, 7, 8]);

		var run = HubProgram.Run([
			tool, mods.Folder, .. options, "--resource", "ResourceBuffer",
			"--from", "COLOR0:R8G8B8A8_UNORM, TEXCOORD0:R16G16_FLOAT",
			"--to", "TEXCOORD0:R16G16_FLOAT"]);

		Assert.Equal(0, run.ExitCode);
		Assert.Equal([5, 6, 7, 8], Buffer(mods));
		Assert.Contains("stride = 4", mods.Read("mod.ini"));
	}

	[Theory]
	[InlineData("--resource", "blend", "--manual", "--map", "1=2")]
	[InlineData("--map", "blend", "--manual", "--resource", "ResourceBuffer")]
	[InlineData("--map", "blend", "--manual", "--resource", "ResourceBuffer", "--map", "one=two")]
	[InlineData("--from", "layout", "--resource", "ResourceBuffer", "--to", "TEXCOORD0:R16G16_FLOAT")]
	[InlineData("--to", "layout", "--resource", "ResourceBuffer", "--from", "TEXCOORD0:R16G16_FLOAT", "--to", "TEXCOORD0:NO_SUCH_FORMAT")]
	public void A_missing_or_wrong_value_is_named_and_nothing_runs(string named, string tool, params string[] options)
	{
		using var mods = Mod(BlendStride, BlendVertex(0, 1, 2, 3));
		var before = mods.Files();

		var run = HubProgram.Run([tool, mods.Folder, .. options]);

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(named, run.Output);
		FileSet.AssertEqual(before, mods.Files());
	}

	private static OutdatedMods Mod(int stride, byte[] buffer)
	{
		var mods = new OutdatedMods();
		mods.Write("mod.ini", $"[ResourceBuffer]\ntype = Buffer\nstride = {stride}\nfilename = mod.buf\n");
		File.WriteAllBytes(mods.PathOf("mod.buf"), buffer);

		return mods;
	}

	private static byte[] Buffer(OutdatedMods mods) => File.ReadAllBytes(mods.PathOf("mod.buf"));

	private static byte[] BlendVertex(params uint[] bones)
	{
		var vertex = new byte[BlendStride];
		for (var i = 0; i < bones.Length; i++)
		{
			BinaryPrimitives.WriteSingleLittleEndian(vertex.AsSpan(4 * i), 0.25f);
			BinaryPrimitives.WriteUInt32LittleEndian(vertex.AsSpan(16 + 4 * i), bones[i]);
		}

		return vertex;
	}
}
