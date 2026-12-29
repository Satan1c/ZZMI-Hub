using System.IO.Pipelines;
using System.Text;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
public sealed class AppReleasesTests : IDisposable
{
	private const string Repository = "me/hub";
	private const string Asset = "ZZMI-Hub-GUI-win-x64.exe";
	private static readonly byte[] Content = [.. Enumerable.Range(0, 300_000).Select(i => (byte)i)];
	private static readonly byte[] Manifest = SigningKey.Manifest("v1.0.1", (Asset, Content));
	private static readonly UpdateOffer Offer = new(Repository, "v1.0.1", Asset);
	private static readonly string AssetUrl = FakeGitHub.AssetUrl(Repository, "1.0.1", Asset);

	public static TheoryData<string, int> TooLarge => new()
	{
		{ UpdateManifest.FileName, UpdateManifest.MaxBytes + 1 },
		{ UpdateManifest.SignatureName, UpdateManifest.MaxSignatureBytes + 1 },
	};

	private readonly FakeGitHub _github = new();
	private readonly TempFolder _folder = new();

	public AppReleasesTests() => _github.PublishSigned(Repository, "1.0.1", (Asset, Content));

	private AppReleases Releases => new(_github.Client, keys: SigningKey.Known);

	private static CancellationToken Cancel => TestContext.Current.CancellationToken;

	private string Target => Path.Combine(_folder.Path, "app.new");

	public void Dispose() => _folder.Dispose();

	private static Pipe Started()
	{
		var pipe = new Pipe();
		Content.AsSpan(0, 1000).CopyTo(pipe.Writer.GetSpan(1000));
		pipe.Writer.Advance(1000);

		return pipe;
	}

	private Task Download() => Releases.Download(Offer, "1.0.0", Target, cancel: Cancel);

	private void Publish(params (string Name, byte[] Content)[] signed) => _github.Publish(Repository, "1.0.1", [(Asset, Content), .. signed]);

	private void AssertNothingLeft() => Assert.Empty(Directory.EnumerateFileSystemEntries(_folder.Path));

	private static async Task<MessageCode> Refusal(Func<Task> download) =>
		(await Assert.ThrowsAsync<MessageException>(download)).Payload.Code;

	private async Task AssertRefusedBeforeTheProgramIsAskedFor(MessageCode reason, Func<Task>? download = null)
	{
		Assert.Equal(reason, await Refusal(download ?? Download));
		Assert.DoesNotContain(AssetUrl, _github.Asked);
		AssertNothingLeft();
	}

	[Fact]
	public async Task A_newer_release_is_offered_with_the_file_for_this_system() =>
		Assert.Equal(Offer, await Releases.Newer(Repository, "1.0.0", "win-x64", Cancel));

	[Theory]
	[InlineData("linux-x64")]
	[InlineData("win-arm64")]
	public async Task A_release_without_a_file_for_this_system_is_offered_without_one(string runtime) =>
		Assert.Equal(Offer with { Asset = null }, await Releases.Newer(Repository, "1.0.0", runtime, Cancel));

	[Fact]
	public async Task A_repository_that_shows_no_release_is_named_as_the_reason()
	{
		var failure = await Assert.ThrowsAsync<MessageException>(() => Releases.Newer("me/unreleased", "1.0.0", "win-x64", Cancel));

		Assert.Equal(Message.Of(MessageCode.AppReleaseMissing, "me/unreleased"), failure.Payload);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task A_release_signed_with_the_main_or_the_spare_key_is_saved(bool spare)
	{
		Publish((spare ? SigningKey.Spare : SigningKey.Main).Signed(Manifest));

		await Download();

		Assert.Equal(Content, File.ReadAllBytes(Target));
	}

	[Fact]
	public async Task A_release_signed_with_another_key_is_refused()
	{
		Publish(new SigningKey().Signed(Manifest));

		await AssertRefusedBeforeTheProgramIsAskedFor(MessageCode.UpdateSignatureWrong);
	}

	[Fact]
	public async Task A_manifest_that_was_changed_after_signing_is_refused()
	{
		Publish((UpdateManifest.FileName, [.. Manifest, (byte)'\n']), (UpdateManifest.SignatureName, SigningKey.Main.Sign(Manifest)));

		await AssertRefusedBeforeTheProgramIsAskedFor(MessageCode.UpdateSignatureWrong);
	}

	[Theory]
	[InlineData("")]
	[InlineData("no signature")]
	public async Task A_signature_that_is_none_is_refused(string signature)
	{
		Publish((UpdateManifest.FileName, Manifest), (UpdateManifest.SignatureName, Encoding.UTF8.GetBytes(signature)));

		await AssertRefusedBeforeTheProgramIsAskedFor(MessageCode.UpdateSignatureWrong);
	}

	[Fact]
	public async Task An_old_signed_release_under_a_new_tag_is_refused()
	{
		Publish(SigningKey.Main.Signed(SigningKey.Manifest("v0.9.0", (Asset, Content))));

		await AssertRefusedBeforeTheProgramIsAskedFor(MessageCode.UpdateSignedForOther);
	}

	[Fact]
	public async Task A_signed_release_that_is_not_newer_is_refused() =>
		await AssertRefusedBeforeTheProgramIsAskedFor(MessageCode.UpdateNotNewer, () => Releases.Download(Offer, "1.0.1", Target, cancel: Cancel));

	[Theory]
	[InlineData("another-file")]
	[InlineData(Asset, Asset)]
	public async Task A_program_that_is_not_signed_exactly_once_is_refused(params string[] listed)
	{
		Publish(SigningKey.Main.Signed(SigningKey.Manifest("v1.0.1", [.. listed.Select(name => (name, Content))])));

		await AssertRefusedBeforeTheProgramIsAskedFor(MessageCode.UpdateFileNotSigned);
	}

	[Fact]
	public async Task A_signed_manifest_in_another_format_is_refused()
	{
		Publish(SigningKey.Main.Signed([.. Manifest, .. "more\n"u8]));

		await AssertRefusedBeforeTheProgramIsAskedFor(MessageCode.UpdateManifestUnreadable);
	}

	[Theory]
	[InlineData(UpdateManifest.FileName)]
	[InlineData(UpdateManifest.SignatureName)]
	public async Task A_release_without_a_manifest_or_its_signature_is_refused(string missing)
	{
		Publish([.. SigningKey.Main.Signed(Manifest).Where(file => file.Name != missing)]);

		await AssertRefusedBeforeTheProgramIsAskedFor(MessageCode.UpdateNotSigned);
	}

	[Theory]
	[MemberData(nameof(TooLarge))]
	public async Task A_manifest_or_signature_that_is_too_large_is_refused(string name, int size)
	{
		_github.Serve(FakeGitHub.AssetUrl(Repository, "1.0.1", name), new byte[size]);

		await AssertRefusedBeforeTheProgramIsAskedFor(MessageCode.ReleaseFileTooLarge);
	}

	[Fact]
	public async Task A_program_without_built_in_keys_refuses_every_update() =>
		await AssertRefusedBeforeTheProgramIsAskedFor(
			MessageCode.UpdateKeysMissing, () => new AppReleases(_github.Client, keys: new UpdateKeys()).Download(Offer, "1.0.0", Target, cancel: Cancel));

	[Fact]
	public async Task A_program_that_is_not_the_signed_one_is_deleted()
	{
		_github.Serve(AssetUrl, [1, 2, 3]);

		Assert.Equal(MessageCode.DataChecksumMismatch, await Refusal(Download));
		AssertNothingLeft();
	}

	[Fact]
	public async Task An_interrupted_download_is_deleted()
	{
		var pipe = Started();
		await pipe.Writer.CompleteAsync(new IOException("connection lost"));
		_github.Serve(AssetUrl, () => new StreamContent(pipe.Reader.AsStream()));

		await Assert.ThrowsAnyAsync<IOException>(Download);

		AssertNothingLeft();
	}

	[Fact]
	public async Task A_download_that_goes_silent_is_given_up_and_deleted()
	{
		var pipe = Started();
		await pipe.Writer.FlushAsync(Cancel);
		_github.Serve(AssetUrl, () => new StreamContent(pipe.Reader.AsStream()));
		using var files = await new CheckedRelease(_github.Client) { StallLimit = TimeSpan.FromMilliseconds(50) }.OpenTagged(Repository, "1.0.1", Cancel);

		Assert.Equal(MessageCode.DownloadStalled, await Refusal(() => files.Save(Asset, "", Target, cancel: Cancel)));
		AssertNothingLeft();
	}

	[Fact]
	public async Task A_program_that_is_larger_than_allowed_is_deleted()
	{
		_github.Serve(AssetUrl, new byte[1001]);
		using var files = await new CheckedRelease(_github.Client) { MaxSavedBytes = 1000 }.OpenTagged(Repository, "1.0.1", Cancel);

		Assert.Equal(MessageCode.ReleaseFileTooLarge, await Refusal(() => files.Save(Asset, ReleaseChecksum.Of(new byte[1001]), Target, cancel: Cancel)));
		AssertNothingLeft();
	}

	[Fact]
	public void The_built_in_keys_are_the_two_of_the_developer_and_can_be_read()
	{
		Assert.Equal(["Keys/main.pem", "Keys/spare.pem"], typeof(UpdateKeys).Assembly.GetManifestResourceNames().Order());

		Assert.False(UpdateKeys.BuiltIn.HaveSigned([], []));
	}

	[Fact]
	public async Task A_download_of_another_running_copy_is_left_alone()
	{
		await using (var other = new FileStream(Target, FileMode.Create, FileAccess.Write, FileShare.None))
			await Assert.ThrowsAnyAsync<IOException>(Download);

		Assert.True(File.Exists(Target));
	}
}
