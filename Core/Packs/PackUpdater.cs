using ZZMI_Hub.Core.Git;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Packs;

public sealed class PackUpdater
{
	public const string ManifestFile = "manifest.json";
	public const string RecordFile = ".source-commit";
	public const long MaxPackBytes = 256L * 1024 * 1024;
	private const string LinkMode = "120000 ";
	private static readonly string[] SafeGit =
		["-c", "core.symlinks=false", "-c", "protocol.ext.allow=never", "-c", "core.hooksPath=/dev/null"];

	private readonly TimeSpan _timeout;
	private readonly PackDisk _disk;
	private readonly long _maxBytes;

	public PackUpdater() : this(GitProcess.NetworkTimeout, PackDisk.Real)
	{
	}

	internal PackUpdater(TimeSpan timeout, PackDisk disk, long maxBytes = MaxPackBytes) =>
		(_timeout, _disk, _maxBytes) = (timeout, disk, maxBytes);

	public PackUpdate Check(string name, string? url, string folder, CancellationToken cancel = default)
	{
		if (url is null)
			return NoSource(name);

		try
		{
			var remote = Remote(url, cancel);

			return remote == Recorded(folder)
				? new PackUpdate(UpdateState.UpToDate, Message.Of(MessageCode.UpdateUpToDate, name))
				: new PackUpdate(UpdateState.Available, Message.Of(MessageCode.UpdateAvailable, name, Short(remote)));
		}
		catch (Exception exception) when (IsExpected(exception))
		{
			return Failed(name, exception);
		}
	}

	public PackUpdate Apply(
		string name, string? url, string folder, Action<string> validate, CancellationToken cancel = default)
	{
		if (url is null)
			return NoSource(name);

		try
		{
			var commit = Install(url, folder, validate, cancel);

			return new PackUpdate(UpdateState.Updated, Message.Of(MessageCode.Updated, name, Short(commit)));
		}
		catch (Exception exception) when (IsExpected(exception))
		{
			return Failed(name, exception);
		}
	}

	private string Remote(string url, CancellationToken cancel)
	{
		var output = GitProcess.Output(
			[.. SafeGit, "ls-remote", "--", url, "HEAD"], timeout: _timeout, cancel: cancel);
		var commit = output.Split('\t')[0].Trim();

		return commit.Length >= 40 && commit.All(Uri.IsHexDigit)
			? commit
			: throw new MessageException(MessageCode.Empty, GitAddress.Redact(url));
	}

	private string Install(string url, string folder, Action<string> validate, CancellationToken cancel)
	{
		var (fresh, aside) = Beside(folder);
		var pack = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
		Recover(folder, aside);

		try
		{
			var commit = Clone(url, fresh, pack, cancel);
			Prepare(fresh, pack, commit, validate);
			Swap(folder, fresh, aside);

			return commit;
		}
		finally
		{
			_disk.Discard(fresh);
		}
	}

	private string Clone(string url, string target, string pack, CancellationToken cancel)
	{
		GitProcess.Output(
			[.. SafeGit, "clone", "--quiet", "--depth", "1", "--single-branch", "--", url, target],
			timeout: _timeout, cancel: cancel);

		if (CommittedLink(target, cancel) is { } link)
			throw Linked(pack, link);

		return GitProcess.Output([.. SafeGit, "rev-parse", "HEAD"], target, _timeout, cancel).Trim();
	}

	private string? CommittedLink(string clone, CancellationToken cancel)
	{
		// With core.symlinks=false, git checks out a link as a plain file, so links are only visible in the index.
		var index = GitProcess.Output([.. SafeGit, "ls-files", "--stage", "-z"], clone, _timeout, cancel);

		return index.Split('\0', StringSplitOptions.RemoveEmptyEntries)
			.Where(entry => entry.StartsWith(LinkMode, StringComparison.Ordinal))
			.Select(entry => entry[(entry.IndexOf('\t') + 1)..])
			.FirstOrDefault();
	}

	private static (string Fresh, string Aside) Beside(string folder)
	{
		var trimmed = Path.TrimEndingDirectorySeparator(folder);
		var (parent, name) = (Path.GetDirectoryName(trimmed)!, Path.GetFileName(trimmed));

		return (
			Path.Combine(parent, PackFolders.Fresh(name)),
			Path.Combine(parent, PackFolders.Aside(name)));
	}

	private void Recover(string folder, string aside)
	{
		if (!Directory.Exists(folder) && Directory.Exists(aside))
			_disk.Move(aside, folder);
		else
			_disk.Discard(aside);
	}

	private void Prepare(string fresh, string pack, string commit, Action<string> validate)
	{
		_disk.Delete(Path.Combine(fresh, ".git"));
		Refuse(fresh, pack);

		if (!File.Exists(Path.Combine(fresh, ManifestFile)))
			throw new MessageException(MessageCode.PathMissing, ManifestFile);

		validate(fresh);
		File.WriteAllText(Path.Combine(fresh, RecordFile), commit);
	}

	private void Refuse(string fresh, string pack)
	{
		if (PackLinks.Find(fresh) is { } link)
			throw Linked(pack, link);

		if (SizeOf(fresh) > _maxBytes)
			throw Unusable(pack, Message.Of(MessageCode.TooLarge, pack, _maxBytes / 1024 / 1024));
	}

	private static long SizeOf(string folder) =>
		Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Sum(file => new FileInfo(file).Length);

	private static MessageException Linked(string pack, string link) =>
		Unusable(pack, Message.Of(MessageCode.PackHasLink, link));

	private static MessageException Unusable(string pack, Message cause) =>
		new(Message.Of(MessageCode.Unusable, pack).Because(cause));

	private void Swap(string folder, string fresh, string aside)
	{
		_disk.Move(folder, aside);

		try
		{
			_disk.Move(fresh, folder);
		}
		catch
		{
			_disk.Move(aside, folder);
			throw;
		}

		try
		{
			_disk.Delete(aside);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			// Ignored: the new pack is already in place, and the next update deletes the old copy.
		}
	}

	private static string? Recorded(string folder) =>
		OptionalFile.ReadAllTextOrNull(Path.Combine(folder, RecordFile))?.Trim();

	private static bool IsExpected(Exception exception) =>
		exception is MessageException or IOException or UnauthorizedAccessException;

	private static string Short(string commit) => commit[..7];

	private static PackUpdate NoSource(string name) =>
		new(UpdateState.NoSource, Message.Of(MessageCode.NoUpdateSource, name));

	private static PackUpdate Failed(string name, Exception cause) =>
		new(UpdateState.Failed, Message.Of(MessageCode.CouldNotUpdate, name).Because(Message.From(cause)));
}
