using System.Text;
using ZZMI_Hub.Core.Git;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Data.Storage;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
public sealed class SignDataTests : IClassFixture<OwnerKeys>, IDisposable
{
	private const string Data = FixerDataStore.DefaultFileName;
	private const string Theme = "ZZMI-Hub-Theme-Street.zip";
	private const string Restored = "is as it was before";
	private const string Sources =
		"Fixer data in this release was generated from [ZZ-Model-Importer-Assets](https://github.com/Satan1c/ZZ-Model-Importer-Assets) on branch `rewrite`"
		+ " at `0123456`, with LoD meshes from [LoDs](https://github.com/xardas228/LoDs) at `89abcde`.";
	private const string Introduction = $"## Changes\n\n- One\n\n{Sources}\n\n## Checksums\n\n";
	private static readonly byte[] Published = Encoding.UTF8.GetBytes(StoredData.Full);
	private static readonly string Newer = WithNewCommits(StoredData.Full.Replace("Orion", "Nova"));
	private static readonly (string Name, byte[] Content)[] Files = OwnerDesk.ReleaseFiles(Data, Published);

	private readonly OwnerDesk _desk = new();
	private readonly LocalRepository _assets = new(branch: "rewrite");
	private readonly LocalRepository _lods = new();

	public SignDataTests(OwnerKeys keys)
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "The owner signs on macOS or Linux.");

		keys.CopyTo(_desk);
		_desk.CommitAndTag(OwnerDesk.Tag, _desk.PublicKey("main.pem"), _desk.PublicKey("spare.pem"));
		_desk.WriteVersion(OwnerDesk.Tag[1..]);

		_desk.Redirect("https://github.com/Satan1c/ZZ-Model-Importer-Assets.git", _assets);
		_desk.Redirect("https://github.com/xardas228/LoDs.git", _lods);
		_lods.Write("lods.txt", "").Commit("2026-01-01").Import();
		ChangeAssets(Newer);

		PublishRelease();
	}

	public static TheoryData<string> Problems => [.. Spoil.Keys];

	private static readonly Dictionary<string, (string Reason, Action<OwnerDesk> Apply)> Spoil = new()
	{
		["that does not exist"] = ("There is no release", desk => desk.RemoveAnswer("draft")),
		["that is a draft"] = ("still a draft", desk => desk.SetAnswer("draft", "true")),
		["of another commit"] = ("on GitHub, but", desk => desk.SetAnswer("tag-" + OwnerDesk.Tag, new string('a', 40))),
		["without a file"] = ("not exactly the release files", desk =>
			desk.SetAnswer("digests", desk.Answer("digests").Replace(Theme, UpdateManifest.FileName) + "\n")),
		["without a signature"] = ("no signature", desk => desk.Detach(UpdateManifest.SignatureName)),
		["whose notes do not name the commits"] = ("do not name the commits", desk =>
			desk.SetAnswer("notes", desk.Answer("notes").Replace("0123456", "unknown") + "\n")),
		["with a changed manifest"] = ("not signed with a key", desk =>
			desk.Attach(UpdateManifest.FileName, SigningKey.Manifest(OwnerDesk.Tag, [(Data, [9]), .. Files[1..]]))),
		["with a file that is not what GitHub lists"] = ("downloaded files differ", desk => desk.Attach(Theme, [9])),
		["with a file that the manifest does not list"] = ("does not list the published files", desk =>
		{
			desk.Attach(Theme, [9]);
			foreach (var answer in (string[])["digests", "notes"])
				desk.SetAnswer(answer, desk.Answer(answer).Replace(ReleaseChecksum.Of(PublishedTheme), ReleaseChecksum.Of([9])) + "\n");
		}),
	};

	private static byte[] PublishedTheme => Files.Single(file => file.Name == Theme).Content;

	private static string WithNewCommits(string text) => text.Replace("0123456", "7654321").Replace("89abcde", "fedcba9");

	public void Dispose()
	{
		_desk.Dispose();
		_assets.Dispose();
		_lods.Dispose();
	}

	[Theory]
	[InlineData]
	[InlineData("--spare")]
	public void Only_the_data_and_what_describes_it_are_replaced(params string[] options)
	{
		PublishRelease(options);
		var (notes, signature) = (_desk.Answer("notes"), _desk.SignatureSection);

		var outcome = SignData("y\n");

		Assert.True(outcome.ExitCode == 0, outcome.Errors);
		AssertReleaseHas(Encoding.UTF8.GetBytes(Newer), options.Length == 0 ? "main.pem" : "spare.pem");
		Assert.Equal(
			WithNewCommits(notes)
				.Replace(ReleaseChecksum.Of(Published), ReleaseChecksum.Of(Encoding.UTF8.GetBytes(Newer)))
				.Replace(signature, _desk.SignatureSection),
			_desk.Answer("notes"));
		AssertNothingIsLeft();
	}

	[Fact]
	public void The_owner_sees_what_changes()
	{
		var output = SignData("n\n").Output;

		Assert.Contains("Assets commit: 0123456 -> 7654321", output);
		Assert.Contains("characters: 1 added, 1 removed\n  Nova\n", output);
		Assert.Contains("components: 1 added, 1 removed\n  Nova Body\n", output);
		Assert.Contains("hashes: 4 added, 4 removed", output);
		Assert.Contains("transitions: 0 added, 0 removed", output);
		Assert.Contains("WARNING", output);
		Assert.Contains("removed characters:\n  Orion\n", output);
	}

	[Fact]
	public void The_owner_learns_that_only_details_change()
	{
		ChangeAssets(StoredData.With("\"indexCount\": 600", "\"indexCount\": 700"));

		var output = SignData("n\n").Output;

		Assert.Contains("Only details differ", output);
		Assert.DoesNotContain("WARNING", output);
	}

	[Fact]
	public void Data_that_only_has_a_new_date_and_source_is_not_published()
	{
		ChangeAssets(StoredData.Full.Replace("2024-06-01", "2026-12-31").Replace("@0123456", "@7654321"));
		var before = State();

		var outcome = SignData("y\n");

		Assert.True(outcome.ExitCode == 0, outcome.Errors);
		Assert.Contains("nothing was changed", outcome.Output);
		AssertUntouched(before);
	}

	[Fact]
	public void Newer_assets_are_fetched_every_time()
	{
		Assert.Equal(0, SignData("y\n").ExitCode);
		Assert.Contains("nothing was changed", SignData("y\n").Output);

		ChangeAssets(StoredData.Full);

		Assert.Equal(0, SignData("y\n").ExitCode);
		AssertReleaseHas(Published, "main.pem");
	}

	[Theory]
	[InlineData("n\n")]
	[InlineData("")]
	public void Nothing_changes_without_a_yes(string answer)
	{
		Directory.Delete(_desk.PrivateKeys, recursive: true);

		AssertRefused("Nothing was signed or published", answer);
	}

	[Fact]
	public void Nothing_changes_without_the_private_key()
	{
		Directory.Delete(_desk.PrivateKeys, recursive: true);

		AssertRefused("main-private.pem does not exist");
	}

	[Fact]
	public void Nothing_changes_with_a_private_key_that_the_program_does_not_know()
	{
		File.Copy(Path.Combine(_desk.PrivateKeys, "spare-private.pem"), Path.Combine(_desk.PrivateKeys, "main-private.pem"), overwrite: true);

		AssertRefused("does not belong to");
	}

	[Theory]
	[MemberData(nameof(Problems))]
	public void Nothing_changes_for_a_release(string problem)
	{
		var (reason, apply) = Spoil[problem];
		apply(_desk);

		AssertRefused(reason);
	}

	[Theory]
	[InlineData(Data)]
	[InlineData(UpdateManifest.FileName)]
	[InlineData(UpdateManifest.SignatureName)]
	[InlineData("notes")]
	public void The_earlier_files_are_put_back_when_publishing_fails(string broken)
	{
		_desk.SetAnswer("broken-" + broken, "");

		AssertRefused(Restored);
	}

	[Fact]
	public void The_owner_learns_how_to_repair_a_release_that_could_not_be_put_back()
	{
		_desk.SetAnswer("broken-" + UpdateManifest.FileName, "always");

		var outcome = SignData("y\n");

		Assert.NotEqual(0, outcome.ExitCode);
		Assert.DoesNotContain(Restored, outcome.Errors);
		Assert.Contains($"{Data}: the earlier file", outcome.Errors);
		Assert.Contains($"{UpdateManifest.FileName}: missing or damaged", outcome.Errors);
		Assert.Contains($"gh release upload {OwnerDesk.Tag}", outcome.Errors);
		Assert.Equal(Published, File.ReadAllBytes(Path.Combine(_desk.Repository, "build/release-backup", OwnerDesk.Tag, Data)));
		AssertNothingIsLeft();
	}

	private void PublishRelease(params string[] options)
	{
		_desk.Build(Files);
		_desk.Draft(Files);
		_desk.SetAnswer("notes", Introduction + _desk.Answer("notes") + "\n");

		var outcome = _desk.Run(OwnerDesk.SignRelease, "y\n", [OwnerDesk.Tag, .. options]);
		Assert.True(outcome.ExitCode == 0, outcome.Errors);
	}

	private void ChangeAssets(string data) => _assets.Write("data.json", data).Commit("2026-01-01").Import();

	private RunOutcome SignData(string answer) => _desk.Run(OwnerDesk.SignData, answer, []);

	private string[] State() =>
		[.. _desk.Attached.Select(file => $"{ReleaseChecksum.Of(file.Content)}  {file.Name}").Order(StringComparer.Ordinal), _desk.Answer("notes")];

	private void AssertReleaseHas(byte[] data, string key)
	{
		var files = _desk.Attached.ToDictionary(file => file.Name, file => file.Content);
		var manifest = files[UpdateManifest.FileName];

		Assert.Equal(data, files[Data]);
		Assert.Equal(SigningKey.Manifest(OwnerDesk.Tag, [(Data, data), .. Files[1..]]), manifest);
		Assert.True(new UpdateKeys(_desk.PublicKey(key).Text).HaveSigned(manifest, files[UpdateManifest.SignatureName]));
		Assert.All(Files[1..], file => Assert.Equal(file.Content, files[file.Name]));
		Assert.Equal(Files.Length + 2, files.Count);
	}

	private void AssertRefused(string reason, string answer = "y\n")
	{
		var before = State();

		var outcome = SignData(answer);

		Assert.NotEqual(0, outcome.ExitCode);
		Assert.Contains(reason, outcome.Errors);
		AssertUntouched(before);
	}

	private void AssertUntouched(string[] before)
	{
		Assert.Equal(before, State());
		AssertNothingIsLeft();
	}

	private void AssertNothingIsLeft()
	{
		_desk.AssertNothingTemporaryIsLeft();
		Assert.Single(GitProcess.Output(["worktree", "list"], _desk.Repository).Trim().Split('\n'));
	}
}
