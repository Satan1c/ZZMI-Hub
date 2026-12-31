using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Gui.Themes.Install;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Project;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
public sealed class UpdateManifestTests
{
	private const string Repository = "me/hub";
	private const string Version = "1.0.1";
	private const int MaxBytesInFirstRelease = 64 * 1024;

	private static readonly (string Name, byte[] Content)[] Files =
		[.. File.ReadAllLines(SourceTree.PathOf(OwnerDesk.FileList)).Append("ZZMI-Hub-Later_1.0.zip").Select((name, i) => (name, new[] { (byte)i }))];

	public static TheoryData<string> Used =>
		[ProgramAssets.For("win-x64")!, ProgramAssets.For("linux-x64")!, FixerDataStore.DefaultFileName, ThemeDownload.StreetAsset];

	[Theory]
	[MemberData(nameof(Used))]
	public async Task A_file_that_the_app_uses_is_found_in_a_signed_list_with_files_that_it_does_not_know(string name)
	{
		var cancel = TestContext.Current.CancellationToken;
		var github = new FakeGitHub();
		github.PublishSigned(Repository, Version, Files);

		using var release = await new CheckedRelease(github.Client).OpenTagged(Repository, Version, cancel);
		var checksumOf = await new SignedManifests(SigningKey.Known).Checksums(release, cancel);

		Assert.Equal(ReleaseChecksum.Of(Files.Single(file => file.Name == name).Content), checksumOf(name));
	}

	// Copies of 1.0.0 keep their limit, whatever later versions allow.
	[Fact]
	public void The_signed_list_is_small_enough_for_the_first_release() =>
		Assert.InRange(SigningKey.Manifest("v" + Version, Files).Length, 1, MaxBytesInFirstRelease);
}
