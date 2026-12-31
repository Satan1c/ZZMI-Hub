using System.Diagnostics;
using System.Text;
using ZZMI_Hub.Core.Git;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Project;

namespace ZZMI_Hub.Tests.Updates;

internal sealed class OwnerDesk : IDisposable
{
	public const string Tag = "v1.0.1";
	public const string Helpers = "scripts/common.sh";
	public const string CreateKeys = "scripts/create_update_keys.sh";
	public const string CheckKeys = ".github/scripts/check_update_keys.sh";
	public const string SigningHelpers = "scripts/signing.sh";
	public const string SignRelease = "scripts/sign_release.sh";
	public const string DataChanges = "scripts/data_changes.sh";
	public const string SignData = "scripts/sign_data.sh";
	public const string PublishApp = "scripts/publish.sh";
	public const string ListFiles = ".github/scripts/list_release_files.sh";
	public const string WriteChecksums = ".github/scripts/write_checksums.sh";
	public const string CheckChecksums = ".github/scripts/check_checksums.sh";
	public const string RemoveStaleFiles = ".github/scripts/remove_stale_files.sh";
	public const string PublishJob = "Draft GitHub Release";
	public const string FileList = ".github/release-files.txt";
	private static readonly string FakeTools = SourceTree.PathOf("Tests/Updates/FakeTools");

	private static readonly string[] Copied =
	[
		Helpers, CreateKeys, CheckKeys, SigningHelpers, SignRelease, DataChanges, SignData, PublishApp,
		ListFiles, WriteChecksums, CheckChecksums, RemoveStaleFiles, FileList,
	];

	private readonly TempFolder _folder = new();
	private string _checksums = "";

	public OwnerDesk()
	{
		foreach (var script in Copied)
			Copy(SourceTree.PathOf(script), Path.Combine(Repository, script));

		Directory.CreateDirectory(Path.Combine(Release, "assets"));
		Directory.CreateDirectory(Temporary);
	}

	public string Repository => Path.Combine(_folder.Path, "repository");

	public string PrivateKeys => Path.Combine(_folder.Path, "ZZMI-Hub-keys");

	public string PublicKeys => Path.Combine(Repository, "Core/Updates/Keys");

	private string Release => Path.Combine(_folder.Path, "release");

	private string Temporary => Path.Combine(_folder.Path, "temporary");

	private string StepOutput => Path.Combine(_folder.Path, "output");

	public string Built => Path.Combine(_folder.Path, "built");

	public string Commit => GitProcess.Output(["rev-parse", Tag], Repository).Trim();

	public string SignatureSection =>
		$"## Signature\n\n```\n{Convert.ToBase64String(Attached.Single(file => file.Name == UpdateManifest.SignatureName).Content)}\n```";

	public bool IsDraft => Answer("draft") == "true";

	public (string Name, byte[] Content)[] Attached =>
		[.. Directory.EnumerateFiles(Path.Combine(Release, "assets")).Select(path => (Path.GetFileName(path), File.ReadAllBytes(path)))];

	public static (string Name, byte[] Content)[] ReleaseFiles(string first, byte[] content) =>
	[
		(first, content),
		.. File.ReadAllLines(SourceTree.PathOf(FileList)).Where(name => name != first).Select((name, i) => (name, new[] { (byte)(10 + i) })),
	];

	public void Dispose() => _folder.Dispose();

	public (string Name, string Text) PublicKey(string name) => (name, File.ReadAllText(Path.Combine(PublicKeys, name)));

	public void Redirect(string url, LocalRepository repository) =>
		File.AppendAllText(Path.Combine(_folder.Path, ".gitconfig"), $"[url \"{repository.Url}\"]\n\tinsteadOf = {url}\n");

	public RunOutcome Run(string script, params string[] arguments) => Run(script, "", arguments);

	public RunOutcome Run(string script, string input, string[] arguments)
	{
		using var process = Process.Start(Describe(script, arguments))!;
		var output = process.StandardOutput.ReadToEndAsync();
		var errors = process.StandardError.ReadToEndAsync();

		process.StandardInput.Write(input);
		process.StandardInput.Close();
		process.WaitForExit();

		return new RunOutcome(process.ExitCode, output.GetAwaiter().GetResult(), errors.GetAwaiter().GetResult());
	}

	public void CommitAndTag(string tag, params (string Name, string Text)[] keys)
	{
		var branch = "release-" + tag;
		using var repository = new LocalRepository(Repository, branch);
		foreach (var path in (string[])[FileList, Helpers, PublishApp])
			repository.Write(path, File.ReadAllBytes(Path.Combine(Repository, path)));

		repository.Write("ZZMI-Hub/ZZMI-Hub.csproj", File.ReadAllBytes(Path.Combine(FakeTools, "ZZMI-Hub")));
		foreach (var (name, text) in keys)
			repository.Write("Core/Updates/Keys/" + name, text);

		repository.Commit("2026-01-01").Import();
		GitProcess.Output(["tag", tag, branch], Repository);
		SetAnswer("tag-" + tag, GitProcess.Output(["rev-parse", tag], Repository));
	}

	public void Make(params (string Name, byte[] Content)[] files)
	{
		Directory.CreateDirectory(Built);
		foreach (var (name, content) in files)
			File.WriteAllBytes(Path.Combine(Built, name), content);

		File.Delete(StepOutput);
		var outcome = Run(WriteChecksums, ["files", .. files.Select(file => Path.Combine(Built, file.Name))]);
		Assert.True(outcome.ExitCode == 0, outcome.Errors);
		_checksums = string.Join('\n', File.ReadAllLines(StepOutput)[1..^1]);
	}

	public void Build(params (string Name, byte[] Content)[] files)
	{
		Make(files);

		var list = Run(ListFiles, Built);
		Assert.True(list.ExitCode == 0, list.Output + list.Errors);

		SetAnswer("runs", $"7 push {Tag} {Commit} success\n");
		SetAnswer("jobs", $"69 success Generate fixer data\n70 success {PublishJob}\n");
		SetAnswer("log", "");
		Log($"##[group]Run bash {ListFiles} dist\n{list.Output}##[endgroup]\n");
	}

	public void Log(string lines) => SetAnswer("log",
		Answer("log") + "\n" + string.Concat(lines.TrimEnd().Split('\n').Select(line => $"2026-12-29T11:00:00.1234567Z {line}\n")));

	public void Draft(params (string Name, byte[] Content)[] files)
	{
		foreach (var (name, content) in files)
			Attach(name, content);

		SetAnswer("draft", "true");
		SetAnswer("published", "");
		SetAnswer("digests", string.Concat(files.Select(file => $"sha256:{ReleaseChecksum.Of(file.Content)}  {file.Name}\n")));
		SetAnswer("notes", string.Concat(files.Select(file => $"| `{file.Name}` | `{ReleaseChecksum.Of(file.Content)}` |\n")));
	}

	public void WriteVersion(string version) => File.WriteAllText(
		Path.Combine(Repository, "Directory.Build.props"), $"<Project><PropertyGroup><Version>{version}</Version></PropertyGroup></Project>\n");

	public void Attach(string name, byte[] content) => File.WriteAllBytes(Path.Combine(Release, "assets", name), content);

	public void Detach(string name) => File.Delete(Path.Combine(Release, "assets", name));

	public string Answer(string name) => File.ReadAllText(Path.Combine(Release, name)).Trim();

	public void SetAnswer(string name, string text) => File.WriteAllText(Path.Combine(Release, name), text);

	public void RemoveAnswer(string name) => File.Delete(Path.Combine(Release, name));

	public void AssertNothingTemporaryIsLeft() => Assert.Empty(Directory.EnumerateFileSystemEntries(Temporary));

	public void AssertNotPublished()
	{
		Assert.DoesNotContain(Attached, file => file.Name is UpdateManifest.FileName or UpdateManifest.SignatureName);
		AssertNothingTemporaryIsLeft();
	}

	private ProcessStartInfo Describe(string script, string[] arguments) => new("bash", [Path.Combine(Repository, script), .. arguments])
	{
		WorkingDirectory = Repository,
		RedirectStandardInput = true,
		RedirectStandardOutput = true,
		RedirectStandardError = true,
		StandardOutputEncoding = Encoding.UTF8,
		StandardErrorEncoding = Encoding.UTF8,
		Environment =
		{
			["PATH"] = FakeTools + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH"),
			["HOME"] = _folder.Path,
			["TMPDIR"] = Temporary,
			["FAKE_RELEASE"] = Release,
			["GITHUB_OUTPUT"] = StepOutput,
			["CHECKSUMS"] = _checksums,
		},
	};

	private static void Copy(string source, string target)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(target)!);
		File.Copy(source, target);
	}
}
