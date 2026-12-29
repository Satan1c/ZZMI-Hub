using System.Buffers;
using System.Text.Json;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Core.Lsp.Xxmi;

public sealed class Installer(HttpClient client, Func<string?>? token = null)
{
	public const string Repository = "xxmi-lang/xxmi-lang";
	private const string Sums = "SHA256SUMS";

	private static readonly SearchValues<char> VersionCharacters =
		SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.-+_");

	private XxmiHost? _host;
	private string? _latest;

	internal Installer(HttpClient client, Func<string?>? token, XxmiHost host)
		: this(client, token) => _host = host;

	private XxmiHost Host => _host ??= XxmiHost.Current();

	public async Task<string> LatestVersion(CancellationToken cancel = default)
	{
		var tag = await new CheckedRelease(client, token).LatestTag(Repository, cancel);
		var version = tag.TrimStart('v');

		if (version.Length == 0 || version.AsSpan().ContainsAnyExcept(VersionCharacters))
			throw new MessageException(MessageCode.LspUnusableTag, tag);

		return _latest = version;
	}

	public async Task<InstallResult> Install(CancellationToken cancel = default)
	{
		try
		{
			var host = Host;
			var version = _latest ?? await LatestVersion(cancel);
			var files = await Download(host, version, cancel);

			var install = Place(host, version, files[0], files[1]);
			var path = host.EnsureOnPath(host);

			return new InstallResult(true, install, null, path is null ? [] : [path]);
		}
		catch (Exception exception) when (IsDownloadFailure(exception))
		{
			return new InstallResult(false, null, Message.From(exception), []);
		}
	}

	public async Task<XxmiInstall?> Cached(CancellationToken cancel = default)
	{
		var host = Host;

		return await InstalledVersion(host, cancel) is { } version ? CachedInstall(host, version) : null;
	}

	public async Task<(InstallResult Result, bool Downloaded)> CachedOrInstall(CancellationToken cancel = default)
	{
		var host = Host;
		if (await InstalledVersion(host, cancel) is not { } version)
			return (await Install(cancel), true);

		var cached = CachedInstall(host, version);

		return (cached is null ? await Restore(host, version, cancel) : new InstallResult(true, cached, null, []), false);
	}

	public Task<ServerCheck> CheckServer(CancellationToken cancel = default) => Handshake.Run(Host, cancel);

	public async Task<Status> Status(bool checkLatest = false, CancellationToken cancel = default)
	{
		var host = Host;
		var installed = File.Exists(host.ServerPath);
		var version = installed ? await ServerVersion.Read(host, cancel) : null;
		var onPath = PathVariable.Contains(Environment.GetEnvironmentVariable("PATH"), host.InstallFolder, host.Platform.IsWindows);

		if (!checkLatest)
			return new Status(host.ServerPath, installed, version, onPath, null, null);

		try
		{
			return new Status(host.ServerPath, installed, version, onPath, await LatestVersion(cancel), null);
		}
		catch (Exception exception) when (exception is HttpRequestException or InvalidDataException or MessageException or JsonException)
		{
			return new Status(host.ServerPath, installed, version, onPath, null, Message.From(exception));
		}
	}

	private async Task<InstallResult> Restore(XxmiHost host, string version, CancellationToken cancel)
	{
		try
		{
			var files = await Download(host, version, cancel);

			return new InstallResult(true, Place(host, version, files[0], files[1], replaceServer: false), null, []);
		}
		catch (Exception exception) when (IsDownloadFailure(exception))
		{
			return new InstallResult(false, null, Message.From(exception), []);
		}
	}

	private static XxmiInstall? CachedInstall(XxmiHost host, string version)
	{
		var install = Locate(host, version);

		return File.Exists(install.VsixPath) && File.Exists(Path.Combine(install.EditorsFolder, "manifest.json")) ? install : null;
	}

	private static async Task<string?> InstalledVersion(XxmiHost host, CancellationToken cancel) =>
		File.Exists(host.ServerPath) ? await ServerVersion.Read(host, cancel) : null;

	private static bool IsDownloadFailure(Exception exception) => exception is HttpRequestException or IOException
		or UnauthorizedAccessException or InvalidDataException or MessageException or JsonException;

	private async Task<IReadOnlyList<byte[]>> Download(XxmiHost host, string version, CancellationToken cancel)
	{
		string[] assets = [host.Platform.ZipName(version), Platform.VsixName(version)];
		var fetch = await new CheckedRelease(client, token, Sums).FetchTagged(Repository, version, assets, cancel);

		return fetch is { Outcome: ReleaseOutcome.Downloaded, Value: { } files }
			? files
			: throw new MessageException(fetch.CouldNotDownload(string.Join(", ", assets)));
	}

	private static XxmiInstall Place(XxmiHost host, string version, byte[] zip, byte[] vsix, bool replaceServer = true)
	{
		var install = Locate(host, version);

		using var archive = new ReleaseZip(zip, host.Platform);
		Directory.CreateDirectory(install.CacheFolder);
		archive.ExtractEditors(install.CacheFolder);
		File.WriteAllBytes(install.VsixPath, vsix);
		if (replaceServer)
			archive.ExtractPrograms(host.InstallFolder);

		return install;
	}

	private static XxmiInstall Locate(XxmiHost host, string version)
	{
		var cache = Path.Combine(host.CacheFolder, version);

		return new XxmiInstall(version, host.ServerPath, cache, Path.Combine(cache, Platform.VsixName(version)));
	}
}
