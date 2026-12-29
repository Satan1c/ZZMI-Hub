using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Settings.Releases;

[Trait("Area", "Settings")]
public sealed class SignedDataTests : IDisposable
{
	private static readonly byte[] Manifest = SigningKey.Manifest("v" + ReleaseSite.Version, (ReleaseSite.Asset, DataDownload.Valid));

	private readonly DataDownload _download = new();

	public void Dispose() => _download.Dispose();

	[Fact]
	public async Task Data_signed_with_the_spare_key_is_installed()
	{
		Publish(SigningKey.Spare.Signed(Manifest));

		Assert.True((await _download.Run()).Changed);
		Assert.Equal(DataDownload.Valid, _download.Content);
	}

	[Theory]
	[InlineData(UpdateManifest.FileName)]
	[InlineData(UpdateManifest.SignatureName)]
	public async Task Data_of_a_release_that_is_not_signed_is_refused(string missing)
	{
		Publish(SigningKey.Main.Signed(Manifest).Where(file => file.Name != missing));

		await AssertRefusedBeforeTheDataIsAskedFor(MessageCode.UpdateNotSigned);
	}

	[Fact]
	public async Task Data_signed_by_somebody_else_is_refused()
	{
		Publish(new SigningKey().Signed(Manifest));

		await AssertRefusedBeforeTheDataIsAskedFor(MessageCode.UpdateSignatureWrong);
	}

	[Fact]
	public async Task Signed_data_of_another_release_is_refused()
	{
		Publish(SigningKey.Main.Signed(SigningKey.Manifest("v1.2.2", (ReleaseSite.Asset, DataDownload.Valid))));

		await AssertRefusedBeforeTheDataIsAskedFor(MessageCode.UpdateSignedForOther);
	}

	[Fact]
	public async Task Data_that_the_developer_did_not_list_is_refused()
	{
		Publish(SigningKey.Main.Signed(SigningKey.Manifest("v" + ReleaseSite.Version, ("other.bin", DataDownload.Valid))));

		await AssertRefusedBeforeTheDataIsAskedFor(MessageCode.UpdateFileNotSigned);
	}

	[Fact]
	public async Task Data_that_is_not_the_signed_data_is_refused_even_when_the_notes_list_it()
	{
		var signed = SigningKey.Manifest("v" + ReleaseSite.Version, (ReleaseSite.Asset, "signed"u8.ToArray()));
		Publish(SigningKey.Main.Signed(signed));

		await AssertRefused(MessageCode.DataChecksumMismatch);
	}

	[Fact]
	public async Task A_program_without_built_in_keys_refuses_all_data()
	{
		Publish(SigningKey.Main.Signed(Manifest));

		await AssertRefusedBeforeTheDataIsAskedFor(MessageCode.UpdateKeysMissing, new UpdateKeys());
	}

	private void Publish(IEnumerable<(string Name, byte[] Content)> signed)
	{
		_download.Site.PublishSigned(ReleaseSite.Own, DataDownload.Valid, signed).Repeat(ReleaseSite.Own, ReleaseSite.Latest);
	}

	private async Task AssertRefusedBeforeTheDataIsAskedFor(MessageCode reason, UpdateKeys? keys = null)
	{
		await AssertRefused(reason, keys);
		Assert.DoesNotContain(ReleaseSite.Page(ReleaseSite.Own), _download.Site.Asked);
	}

	private async Task AssertRefused(MessageCode reason, UpdateKeys? keys = null)
	{
		var result = await _download.Run(keys: keys);

		Assert.Equal((false, reason), (result.Succeeded, result.Message.Cause!.Code));
		_download.AssertUntouched();
	}
}
