using ZZMI_Hub.Core.Git;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Project;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
public sealed class PushReleaseTests : IClassFixture<OwnerKeys>, IDisposable
{
	private const string Script = "scripts/release.sh";

	private readonly OwnerDesk _desk = new();
	private readonly TempFolder _origin = new();

	public PushReleaseTests(OwnerKeys keys)
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "The owner releases on macOS or Linux.");

		keys.CopyTo(_desk);
		File.Copy(SourceTree.PathOf(Script), PathOf(Script));

		_desk.WriteVersion("1.0.1");
		Git("init", "--quiet", "--bare", _origin.Path);
		Git("init", "--quiet", "--initial-branch=main");
		Git("config", "user.name", "Owner");
		Git("config", "user.email", "owner@example.com");
		Git("config", "commit.gpgsign", "false");
		Git("remote", "add", "origin", _origin.Path);
		Git("add", ".");
		CommitAndPush();
	}

	public static TheoryData<string> Problems => [.. Spoil.Keys];

	private static readonly Dictionary<string, (string Reason, Action<PushReleaseTests> Apply)> Spoil = new()
	{
		["with changes that are not committed"] = ("not committed", test => test._desk.WriteVersion("1.0.2")),
		["from another branch"] = ("only from main", test => test.Git("switch", "--quiet", "--create", "other")),
		["from no branch"] = ("only from main", test => test.Git("switch", "--quiet", "--detach")),
		["that is ahead of origin"] = ("1 commits ahead of origin/main and 0 behind", test => test.Commit()),
		["that is behind origin"] = ("0 commits ahead of origin/main and 1 behind", test =>
		{
			test.CommitAndPush();
			test.Git("reset", "--quiet", "--hard", "HEAD~1");
		}),
		["without a committed key"] = ("Keys/spare.pem is not committed", test =>
		{
			test.Git("rm", "--quiet", "--cached", "Core/Updates/Keys/spare.pem");
			test.CommitAndPush();
		}),
		["without a version of three numbers"] = ("no version of the form", test =>
		{
			test._desk.WriteVersion("1.0.1-beta");
			test.CommitAndPush();
		}),
		["with other keys than the tag was built with"] = ("built with other public keys", test =>
		{
			test.Release("y\n");
			File.WriteAllText(test.PathOf("Core/Updates/Keys/spare.pem"), SigningKey.Spare.Public);
			test.CommitAndPush();
		}),
		["that was tagged before"] = ("already this commit", test => test.TagAndPush()),
	};

	public void Dispose()
	{
		_origin.Dispose();
		_desk.Dispose();
	}

	[Fact]
	public void A_new_tag_is_pushed_after_a_yes()
	{
		File.WriteAllText(PathOf("notes.txt"), "not tracked");

		var outcome = Release("y\n");

		Assert.True(outcome.ExitCode == 0, outcome.Errors);
		Assert.Contains($"{OwnerDesk.Tag} (new)", outcome.Output);
		AssertTagged();
	}

	[Fact]
	public void A_tag_of_an_older_commit_is_moved_after_a_yes()
	{
		Assert.Equal(0, Release("y\n").ExitCode);
		var old = Head;
		CommitAndPush();

		var outcome = Release("y\n");

		Assert.True(outcome.ExitCode == 0, outcome.Errors);
		Assert.Contains($"would move from commit {old}", outcome.Output);
		Assert.DoesNotContain("Warning", outcome.Output);
		AssertTagged();
	}

	[Fact]
	public void A_tag_from_before_the_updater_is_moved()
	{
		Git("rm", "--quiet", "--cached", "-r", "Core/Updates/Keys");
		CommitAndPush();
		TagAndPush();
		Git("add", ".");
		CommitAndPush();

		var outcome = Release("y\n");

		Assert.True(outcome.ExitCode == 0, outcome.Errors);
		AssertTagged();
	}

	[Fact]
	public void A_tag_that_differs_from_the_one_on_origin_is_named_before_the_question()
	{
		TagAndPush();
		var remote = Head;
		CommitAndPush();
		var own = Head;
		Git("tag", "--force", OwnerDesk.Tag);
		CommitAndPush();

		var outcome = Release("n\n");

		Assert.Contains($"{OwnerDesk.Tag} is {remote} on origin, but {own} here", outcome.Output);
	}

	[Theory]
	[InlineData("n\n")]
	[InlineData("")]
	public void Nothing_is_pushed_without_a_yes(string answer)
	{
		Assert.NotEqual(0, Release(answer).ExitCode);

		Assert.Empty(TagsOf(_origin.Path));
		Assert.Empty(TagsOf(_desk.Repository));
		_desk.AssertNothingTemporaryIsLeft();
	}

	[Theory]
	[MemberData(nameof(Problems))]
	public void Nothing_is_pushed_for_a_release(string problem)
	{
		var (reason, apply) = Spoil[problem];
		apply(this);
		var tags = TagsOf(_origin.Path);

		var outcome = Release("y\n");

		Assert.NotEqual(0, outcome.ExitCode);
		Assert.Contains(reason, outcome.Errors);
		Assert.Equal(tags, TagsOf(_origin.Path));
		_desk.AssertNothingTemporaryIsLeft();
	}

	private string Head => Git("rev-parse", "HEAD").Trim();

	private RunOutcome Release(string answer) => _desk.Run(Script, answer, []);

	private void AssertTagged()
	{
		Assert.Equal(TagsOf(_origin.Path), TagsOf(_desk.Repository));
		Assert.Equal(Head, GitProcess.Output(["rev-parse", OwnerDesk.Tag + "^{commit}"], _origin.Path).Trim());
		_desk.AssertNothingTemporaryIsLeft();
	}

	private static string TagsOf(string repository) => GitProcess.Output(["for-each-ref", "refs/tags"], repository);

	private void Commit() => Git("commit", "--quiet", "--all", "--allow-empty", "--message=Change");

	private void CommitAndPush()
	{
		Commit();
		Git("push", "--quiet", "origin", "main");
	}

	private void TagAndPush()
	{
		Git("tag", "--annotate", "--message=old", OwnerDesk.Tag);
		Git("push", "--quiet", "origin", OwnerDesk.Tag);
	}

	private string PathOf(string path) => Path.Combine(_desk.Repository, path);

	private string Git(params string[] arguments) => GitProcess.Output(arguments, _desk.Repository);
}
