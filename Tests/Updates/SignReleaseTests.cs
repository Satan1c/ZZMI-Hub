using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
public sealed class SignReleaseTests : IClassFixture<OwnerKeys>, IDisposable
{
	private const string Repository = "me/hub";
	private const string Asset = "ZZMI-Hub-GUI-linux-x64";
	private const string NotBuilt = "not those that the run 7 built";
	private const string NoRun = "missing, unfinished or failed";
	private static readonly byte[] Program = [1, 2, 3];
	private static readonly string Unknown = new('a', 40);

	private static readonly (string Name, byte[] Content)[] Files =
	[
		(Asset, Program),
		("ZZMI-Hub-GUI-win-x64.exe", [4]),
		("ZZMI-FixerData.bin", [5]),
		("ZZMI-Hub-Theme-Street.zip", [6]),
	];

	private readonly OwnerDesk _desk = new();

	public SignReleaseTests(OwnerKeys keys)
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "The owner signs on macOS or Linux.");

		keys.CopyTo(_desk);
		_desk.CommitAndTag(OwnerDesk.Tag, Main, Spare);
		_desk.Build(Files);
		_desk.Draft(Files);
	}

	public static TheoryData<string> Problems => [.. Spoil.Keys];

	private static readonly Dictionary<string, (string Reason, Action<OwnerDesk> Apply)> Spoil = new()
	{
		["already published"] = ("already published", desk => desk.SetAnswer("draft", "false")),
		["of another commit"] = ("on GitHub, but", desk => desk.SetAnswer("tag-" + OwnerDesk.Tag, Unknown)),
		["with an extra file"] = ("not exactly the release files", desk => desk.Draft([.. Files, (Asset + ".old-build", [9])])),
		["without a file"] = ("not exactly the release files", desk => desk.Draft(Files[1..])),
		["with a swapped file that the notes list"] = (NotBuilt, desk => desk.Draft([(Asset, [9]), .. Files[1..]])),
		["with a file that GitHub lists no digest for"] = (NotBuilt, desk =>
			desk.SetAnswer("digests", desk.Answer("digests").Replace("sha256:" + ReleaseChecksum.Of(Program), "null"))),
		["with a file that is not what GitHub lists"] = ("downloaded files differ", desk => desk.Attach(Asset, [9])),
		["with notes that list another file"] = ("release notes do not list", desk =>
			desk.SetAnswer("notes", desk.Answer("notes") + $"\n| `late.zip` | `{new string('a', 64)}` |\n")),
		["without a run"] = (NoRun, desk => desk.SetAnswer("runs", "")),
		["built from another commit"] = (NoRun, desk => desk.SetAnswer("runs", $"7 push {OwnerDesk.Tag} {Unknown} success\n")),
		["built for another tag"] = (NoRun, desk => desk.SetAnswer("runs", $"7 push v1.0.0 {desk.Commit} success\n")),
		["built by a run that was not started by the tag"] = (NoRun, desk =>
			desk.SetAnswer("runs", $"7 workflow_dispatch {OwnerDesk.Tag} {desk.Commit} success\n")),
		["being built again"] = (NoRun, desk => desk.SetAnswer("runs", $"8 push {OwnerDesk.Tag} {desk.Commit} null\n{desk.Answer("runs")}\n")),
		["drafted by a job that failed"] = ("no successful job", desk => desk.SetAnswer("jobs", $"70 failure {OwnerDesk.PublishJob}\n")),
		["without a log"] = ("cannot be read", desk => desk.RemoveAnswer("log")),
		["without files in the log"] = (NotBuilt, desk => desk.SetAnswer("log", "")),
		["with other files in the log"] = (NotBuilt, desk => desk.Build([(Asset, [9]), .. Files[1..]])),
		["with a second list in the log"] = (NotBuilt, desk => desk.Log($"ZZMI-Hub release file: {new string('a', 64)}  {Asset}")),
		["signed with a key that the program does not know"] = ("does not belong to", desk =>
			File.Copy(Path.Combine(desk.PrivateKeys, "spare-private.pem"), Path.Combine(desk.PrivateKeys, "main-private.pem"), overwrite: true)),
	};

	private (string Name, string Text) Main => PublicKey("main.pem");

	private (string Name, string Text) Spare => PublicKey("spare.pem");

	public void Dispose() => _desk.Dispose();

	private (string Name, string Text) PublicKey(string name) => (name, File.ReadAllText(Path.Combine(_desk.PublicKeys, name)));

	private RunOutcome Sign(string answer, params string[] options) => _desk.Run(OwnerDesk.SignRelease, answer, [OwnerDesk.Tag, .. options]);

	private async Task<byte[]> Update()
	{
		using var folder = new TempFolder();
		var github = new FakeGitHub();
		github.Publish(Repository, "1.0.1", _desk.Attached);
		var keys = new UpdateKeys([.. Directory.EnumerateFiles(_desk.PublicKeys).Select(File.ReadAllText)]);
		var target = Path.Combine(folder.Path, "app.new");

		var offer = new UpdateOffer(Repository, OwnerDesk.Tag, Asset);
		await new AppReleases(github.Client, keys: keys).Download(offer, "1.0.0", target, cancel: TestContext.Current.CancellationToken);

		return File.ReadAllBytes(target);
	}

	[Theory]
	[InlineData]
	[InlineData("--spare")]
	public async Task The_app_installs_a_release_that_the_owner_signed(params string[] options)
	{
		var outcome = Sign("y\n", options);

		Assert.True(outcome.ExitCode == 0, outcome.Errors);
		Assert.False(_desk.IsDraft);
		_desk.AssertNothingTemporaryIsLeft();
		Assert.Equal(Program, await Update());
	}

	[Fact]
	public void The_current_version_is_signed_without_naming_it()
	{
		_desk.WriteVersion("1.0.1");

		Assert.Equal(0, _desk.Run(OwnerDesk.SignRelease, "y\n", []).ExitCode);

		Assert.False(_desk.IsDraft);
	}

	[Fact]
	public async Task A_draft_can_be_signed_again()
	{
		_desk.Attach(UpdateManifest.FileName, [0]);
		_desk.Attach(UpdateManifest.SignatureName, [0]);

		Assert.Equal(0, Sign("y\n").ExitCode);

		Assert.Equal(Program, await Update());
	}

	[Fact]
	public void The_release_notes_end_with_the_signature()
	{
		var notes = _desk.Answer("notes");

		Assert.Equal(0, Sign("y\n").ExitCode);

		Assert.Equal($"{notes}\n\n{SignatureSection()}", _desk.Answer("notes"));
	}

	[Fact]
	public void An_old_signature_in_the_release_notes_is_replaced()
	{
		var files = _desk.Answer("notes");
		_desk.SetAnswer("notes", $"## Changes\n\n- One\n\n## Signature\n\n```\nold\n```\n\n## Checksums\n\n{files}\n\n## Signature\n\nolder\n");

		Assert.Equal(0, Sign("y\n").ExitCode);

		Assert.Equal($"## Changes\n\n- One\n\n## Checksums\n\n{files}\n\n{SignatureSection()}", _desk.Answer("notes"));
	}

	[Fact]
	public void A_release_whose_notes_cannot_be_changed_is_not_published()
	{
		_desk.SetAnswer("notes-locked", "");

		var outcome = Sign("y\n");

		Assert.NotEqual(0, outcome.ExitCode);
		Assert.Contains("cannot be added to the release notes", outcome.Errors);
		Assert.True(_desk.IsDraft);
	}

	[Theory]
	[InlineData("n\n")]
	[InlineData("")]
	public void Nothing_is_published_without_a_yes(string answer)
	{
		Assert.NotEqual(0, Sign(answer).ExitCode);

		Assert.True(_desk.IsDraft);
		_desk.AssertNotPublished();
	}

	[Theory]
	[MemberData(nameof(Problems))]
	public void Nothing_is_signed_for_a_release_that_is(string problem)
	{
		var (reason, apply) = Spoil[problem];
		apply(_desk);

		AssertRefused(reason);
	}

	[Fact]
	public void A_release_that_the_version_before_would_refuse_is_not_published()
	{
		_desk.CommitAndTag("v1.0.0", ("main.pem", SigningKey.Main.Public), ("spare.pem", SigningKey.Spare.Public));
		_desk.SetAnswer("published", "v1.0.0\n");

		AssertRefused("v1.0.0 would refuse this release");
	}

	[Fact]
	public void A_release_that_an_older_version_would_refuse_is_not_published()
	{
		_desk.CommitAndTag("v0.9.0", ("main.pem", SigningKey.Main.Public), Spare);
		_desk.CommitAndTag("v1.0.0", Main, Spare);
		_desk.SetAnswer("published", "v0.9.0\nv1.0.0\n");

		AssertRefused("v0.9.0 would refuse this release");
	}

	[Fact]
	public void A_version_that_was_built_before_with_other_keys_is_not_signed()
	{
		_desk.CommitAndTag("moved", Main, ("spare.pem", SigningKey.Spare.Public));
		AddEarlierRun(_desk.Answer("tag-moved"));

		AssertRefused("built with other public keys");
	}

	[Fact]
	public void A_version_that_was_built_before_without_keys_is_signed()
	{
		_desk.CommitAndTag("moved");
		AddEarlierRun(_desk.Answer("tag-moved"));

		Assert.Equal(0, Sign("y\n").ExitCode);
	}

	[Fact]
	public void The_owner_learns_that_an_earlier_build_could_not_be_compared()
	{
		AddEarlierRun(Unknown);

		Assert.Contains($"built at {Unknown}, which cannot be read", Sign("n\n").Output);
	}

	[Fact]
	public void One_key_of_the_version_before_is_enough()
	{
		_desk.CommitAndTag("v1.0.0", ("main.pem", SigningKey.Main.Public), Spare);
		_desk.SetAnswer("published", "v1.0.0\n");

		AssertRefused("v1.0.0 would refuse this release");
		Assert.Equal(0, Sign("y\n", "--spare").ExitCode);
	}

	[Fact]
	public void A_version_before_that_is_another_commit_on_GitHub_is_not_trusted()
	{
		_desk.CommitAndTag("v1.0.0", Main, Spare);
		_desk.SetAnswer("published", "v1.0.0\n");
		_desk.SetAnswer("tag-v1.0.0", Unknown);

		AssertRefused("The tag v1.0.0 is");
	}

	[Fact]
	public void A_version_from_before_the_updater_and_other_tags_do_not_stop_a_release()
	{
		_desk.CommitAndTag("v0.10.0");
		_desk.SetAnswer("published", "v0.10.0\nnightly\n");

		Assert.Equal(0, Sign("y\n").ExitCode);
	}

	[Theory]
	[InlineData("", "true")]
	[InlineData("v1.0.2\n", "false")]
	public void Only_the_highest_version_becomes_the_latest(string published, string latest)
	{
		_desk.CommitAndTag("v1.0.2", Main, Spare);
		_desk.SetAnswer("published", published);

		Assert.Equal(0, Sign("y\n").ExitCode);

		Assert.Equal(latest, _desk.Answer("latest"));
	}

	private string SignatureSection()
	{
		var signature = _desk.Attached.Single(file => file.Name == UpdateManifest.SignatureName).Content;

		return $"## Signature\n\n```\n{Convert.ToBase64String(signature)}\n```";
	}

	private void AddEarlierRun(string commit) =>
		_desk.SetAnswer("runs", $"{_desk.Answer("runs")}\n6 push {OwnerDesk.Tag} {commit} success\n");

	private void AssertRefused(string reason)
	{
		var outcome = Sign("y\n");

		Assert.NotEqual(0, outcome.ExitCode);
		Assert.Contains(reason, outcome.Errors);
		_desk.AssertNotPublished();
	}
}
