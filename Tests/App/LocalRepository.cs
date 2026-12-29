using System.Diagnostics;
using System.Text;
using ZZMI_Hub.Core.Git;

namespace ZZMI_Hub.Tests.App;

internal sealed class LocalRepository : IDisposable
{
	private const string MainBranch = "main";

	private readonly TempFolder _folder = new();
	private readonly MemoryStream _changes = new();
	private readonly MemoryStream _commits = new();
	private readonly string _path;
	private readonly string _branch;
	private bool _hasHistory;

	public LocalRepository(string? path = null, string branch = MainBranch)
	{
		_path = path ?? _folder.Path;
		_branch = "refs/heads/" + branch;

		Directory.CreateDirectory(Path.Combine(GitFolder, "objects"));
		Directory.CreateDirectory(Path.Combine(GitFolder, "refs"));
		File.WriteAllText(Path.Combine(GitFolder, "HEAD"), $"ref: refs/heads/{MainBranch}\n");
		File.WriteAllText(Path.Combine(GitFolder, "config"), "[core]\n\trepositoryformatversion = 0\n");
	}

	private string GitFolder => Path.Combine(_path, ".git");

	public string Url => new Uri(GitFolder).AbsoluteUri;

	public bool IsEmpty => !_hasHistory && _commits.Length == 0;

	public LocalRepository Write(string path, string text) => Write(path, Encoding.UTF8.GetBytes(text));

	public LocalRepository Write(string path, byte[] content) => Add("100644", path, content);

	public LocalRepository Script(string path, string text) => Add("100755", path, Encoding.UTF8.GetBytes(text));

	public LocalRepository Link(string path, string target) => Add("120000", path, Encoding.UTF8.GetBytes(target));

	public LocalRepository Copy(string source, string target)
	{
		Append(_changes, $"C {source} {target}\n");

		return this;
	}

	public LocalRepository Delete(string path)
	{
		Append(_changes, $"D {path}\n");

		return this;
	}

	public LocalRepository Commit(string date) => Commit(DateTimeOffset.Parse(date + "Z", null));

	public LocalRepository Commit(DateTimeOffset date)
	{
		var parent = IsEmpty || _commits.Length > 0 ? "" : $"from {_branch}^0\n";
		var zone = $"{(date.Offset < TimeSpan.Zero ? '-' : '+')}{date.Offset:hhmm}";

		Append(_commits, $"commit {_branch}\ncommitter Test <test@example.invalid> {date.ToUnixTimeSeconds()} {zone}\ndata 0\n{parent}");
		_changes.WriteTo(_commits);
		_changes.SetLength(0);

		return this;
	}

	public string Import()
	{
		if (_commits.Length == 0)
			return _path;

		using var git = Process.Start(GitProcess.StartInfo(["-c", "fastimport.unpackLimit=1", "fast-import", "--quiet"], _path))!;
		_commits.WriteTo(git.StandardInput.BaseStream);
		git.StandardInput.Close();
		git.WaitForExit();
		Assert.Equal(0, git.ExitCode);

		_commits.SetLength(0);
		_hasHistory = true;

		return _path;
	}

	public void Dispose() => _folder.Dispose();

	private LocalRepository Add(string mode, string path, byte[] content)
	{
		Append(_changes, $"M {mode} inline {path}\n");
		AppendData(_changes, content);

		return this;
	}

	private static void Append(MemoryStream stream, string text) => stream.Write(Encoding.UTF8.GetBytes(text));

	private static void AppendData(MemoryStream stream, byte[] content)
	{
		Append(stream, $"data {content.Length}\n");
		stream.Write(content);
		Append(stream, "\n");
	}
}
