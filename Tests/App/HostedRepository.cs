using ZZMI_Hub.Core.Git;

namespace ZZMI_Hub.Tests.App;

internal sealed class HostedRepository : IDisposable
{
	public const string Name = "owner/repo";

	private readonly TempFolder _folder = new();

	public string Clone => Path.Combine(_folder.Path, Name + ".git");

	public string Url => new Uri(Clone).AbsoluteUri;

	public string Host => new Uri(_folder.Path + "/").AbsoluteUri;

	public void Commit(params (string Name, string Text)[] files)
	{
		if (!Directory.Exists(Clone))
			Git(_folder.Path, "init", "--quiet", "--initial-branch=main", Clone);

		foreach (var (name, text) in files)
			Write(name, text);

		Git(Clone, "add", "--all");
		Git(Clone, "-c", "user.name=Test", "-c", "user.email=test@example.com", "-c", "commit.gpgsign=false", "commit", "--quiet", "--message", "Change");
	}

	public void Dispose() => _folder.Dispose();

	private void Write(string name, string text)
	{
		var path = Path.Combine(Clone, name);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, text);
	}

	private static void Git(string folder, params string[] arguments) => GitProcess.Output(arguments, folder);
}
