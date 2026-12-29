using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Host;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Data.Storage;

namespace ZZMI_Hub.Tests.Settings.Releases;

internal sealed class DataDownload : IDisposable
{
	private static readonly byte[] Earlier = "earlier"u8.ToArray();

	private readonly TempFolder _folder = new();

	public DataDownload() => System.IO.File.WriteAllBytes(File, Earlier);

	public static readonly byte[] Valid = System.IO.File.ReadAllBytes(StoredData.Fixture("Format6.bin"));

	public static readonly byte[] TooNew = [.. "ZZFD"u8, 99];

	public ReleaseSite Site { get; } = new();

	public string File => Path.Combine(_folder.Path, FixerDataStore.DefaultFileName);

	public byte[] Content => System.IO.File.ReadAllBytes(File);

	public Task<ReleaseDownload> Run(string? token = null, UpdateKeys? keys = null, CancellationToken? cancel = null) =>
		new ReleaseFixerData(CheckedRelease.CreateClient(Site.Web), () => token, keys ?? SigningKey.Known).Download(
			ReleaseSite.Repository, ReleaseSite.Version, File, cancel ?? TestContext.Current.CancellationToken);

	public void AssertUntouched()
	{
		Assert.Equal(Earlier, Content);
		Assert.Equal([File], Directory.EnumerateFileSystemEntries(_folder.Path));
	}

	public void Dispose() => _folder.Dispose();
}
