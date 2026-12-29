using System.ComponentModel;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.Generator.Git;

namespace ZZMI_Hub.Data.Generator;

public abstract record AssetSource
{
	public const string DefaultRepository = "Satan1c/ZZ-Model-Importer-Assets";
	public const string DefaultLodRepository = "xardas228/LoDs";
	public const string DefaultBranch = "rewrite";

	public static string? BranchOf(string repository) => repository == DefaultRepository ? DefaultBranch : null;

	public abstract string Label { get; }

	public abstract GitRepository Open(IProgress<string>? progress = null);

	public sealed record Local(string Folder) : AssetSource
	{
		public override string Label => "local:" + Path.GetFileName(Path.GetFullPath(Folder).TrimEnd(Path.DirectorySeparatorChar));

		public override GitRepository Open(IProgress<string>? progress = null) =>
			Directory.Exists(Path.Combine(Folder, ".git"))
				? new GitRepository(Folder)
				: throw new MessageException(MessageCode.NotAGitRepository, Folder);
	}

	public sealed record GitHub(string Repository = DefaultRepository, string? CacheRoot = null, string BaseUrl = GitHubCheckout.DefaultBaseUrl, string? Branch = null) : AssetSource
	{
		public override string Label => "github:" + Repository;

		public override GitRepository Open(IProgress<string>? progress = null)
		{
			try
			{
				return GitHubCheckout.Ensure(Repository, CacheRoot, progress, BaseUrl, Branch);
			}
			catch (Exception exception) when (exception is MessageException or Win32Exception)
			{
				throw new MessageException(Message.Of(MessageCode.CouldNotGet, Repository).Because(Message.From(exception)));
			}
		}
	}
}
