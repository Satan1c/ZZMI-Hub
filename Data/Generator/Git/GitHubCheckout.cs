using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Git;

namespace ZZMI_Hub.Data.Generator.Git;

public static class GitHubCheckout
{
	public const string DefaultBaseUrl = "https://github.com/";

	public static string DefaultCacheRoot => Path.Combine(AppFolders.Cache, "repos");

	public static GitRepository Ensure(string ownerAndRepo, string? cacheRoot = null, IProgress<string>? progress = null, string baseUrl = DefaultBaseUrl, string? branch = null)
	{
		var target = Path.Combine(cacheRoot ?? DefaultCacheRoot, ownerAndRepo.Replace('/', '_'));
		var url = $"{baseUrl}{ownerAndRepo}.git";

		if (Directory.Exists(Path.Combine(target, ".git")))
		{
			progress?.Report($"Updating cached clone of {ownerAndRepo}");
			var repository = new GitRepository(target);

			try
			{
				Update(repository, branch ?? repository.Run("symbolic-ref", "--short", "HEAD").Trim());
				return repository;
			}
			catch
			{
				repository.Dispose();
				throw;
			}
		}

		progress?.Report($"Cloning {ownerAndRepo} (history only, contents on demand)");
		Directory.CreateDirectory(Path.GetDirectoryName(target)!);
		Clone(url, target, branch);
		return new GitRepository(target);
	}

	private static void Update(GitRepository repository, string branch)
	{
		repository.Run(GitProcess.NetworkTimeout, "fetch", "--quiet", "origin", $"+refs/heads/{branch}:refs/remotes/origin/{branch}");
		repository.Run("update-ref", $"refs/heads/{branch}", $"refs/remotes/origin/{branch}");
		repository.Run("symbolic-ref", "HEAD", $"refs/heads/{branch}");
	}

	private static void Clone(string url, string target, string? branch)
	{
		string[] pin = branch is null ? [] : ["--branch", branch];

		GitProcess.Output(
			["clone", "--quiet", "--filter=blob:none", "--no-checkout", .. pin, url, target], timeout: GitProcess.NetworkTimeout);
	}
}
