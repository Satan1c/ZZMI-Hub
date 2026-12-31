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
	private const string Tag = "v1.0.1";

	private static readonly (string Name, byte[] Content)[] Files =
		[.. File.ReadAllLines(SourceTree.PathOf(OwnerDesk.FileList)).Append("ZZMI-Hub-Later_1.0.zip").Select((name, i) => (name, new[] { (byte)i }))];

	public static TheoryData<string> Used =>
		[ProgramAssets.For("win-x64")!, ProgramAssets.For("linux-x64")!, FixerDataStore.DefaultFileName, ThemeDownload.StreetAsset];

	[Theory]
	[MemberData(nameof(Used))]
	public void A_file_that_the_app_uses_is_found_among_files_that_it_does_not_know(string name)
	{
		var manifest = UpdateManifest.Parse(SigningKey.Manifest(Tag, Files));

		Assert.Equal(ReleaseChecksum.Of(Files.Single(file => file.Name == name).Content), manifest.ChecksumFor(Tag, name));
	}
}
