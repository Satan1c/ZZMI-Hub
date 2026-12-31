using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
public sealed class RunningProgramTests : IDisposable
{
	private static readonly UpdateOffer Offer = new("me/hub", "v1.0.1", "app");

	private readonly TempFolder _folder = new();

	private RunningProgram Program => new(Path.Combine(_folder.Path, "app"), "linux-x64", IsReleased: true);

	public void Dispose() => _folder.Dispose();

	private static MessageCode? Obstacle(RunningProgram program, UpdateOffer offer) => program.WhyNotReplaceable(offer)?.Code;

	[Fact]
	public void A_program_in_a_folder_of_the_user_can_be_replaced() => Assert.Null(Obstacle(Program, Offer));

	[Fact]
	public void A_development_build_is_not_replaced()
	{
		Assert.False(RunningProgram.Current.IsReleased);
		Assert.Equal(MessageCode.UpdateDevelopmentBuild, Obstacle(Program with { IsReleased = false }, Offer));
	}

	[Fact]
	public void A_release_without_a_file_for_this_system_replaces_nothing() =>
		Assert.Equal(MessageCode.UpdateAssetMissing, Obstacle(Program, Offer with { Asset = null }));

	[Fact]
	public void A_program_in_a_folder_that_is_not_writable_is_not_replaced()
	{
		using var _ = new ReadOnlyFolder(_folder.Path);

		Assert.Equal(MessageCode.LspFolderNotWritable, Obstacle(Program, Offer));
	}

	[Theory]
	[InlineData("osx-arm64", "ZZMI-Hub.app/Contents/MacOS/ZZMI-Hub-GUI")]
	[InlineData("osx-arm64", "ZZMI-Hub-GUI")]
	[InlineData("osx-x64", "ZZMI-Hub.app/Contents/MacOS/ZZMI-Hub-GUI")]
	[InlineData("osx-x64", "ZZMI-Hub-GUI")]
	public void A_program_on_macOS_is_not_replaced(string runtime, string path)
	{
		var program = Program with { Path = Path.Combine(_folder.Path, path), Runtime = runtime };

		Assert.Equal(MessageCode.UpdateAppBundle, Obstacle(program, Offer with { Asset = ProgramAssets.For(runtime) }));
	}
}
