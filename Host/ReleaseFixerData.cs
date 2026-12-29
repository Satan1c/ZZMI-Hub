using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Data.FixerData;

namespace ZZMI_Hub.Host;

public readonly record struct ReleaseDownload(bool Succeeded, Message Message, bool Changed = false);

public sealed class ReleaseFixerData(HttpClient client, Func<string?>? token = null, UpdateKeys? keys = null)
{
	private readonly CheckedRelease _release = new(client, token) { SignedChecksums = new SignedManifests(keys).Checksums };

	public async Task<ReleaseDownload> Download(
		string repository, string version, string output, CancellationToken cancel = default)
	{
		var asset = FixerDataStore.DefaultFileName;
		var fetch = await _release.Fetch(
			repository, version, asset,
			checksum => ReleaseChecksum.FileMatches(output, checksum),
			bytes => Stage(bytes, output),
			cancel);

		return fetch.Outcome switch
		{
			ReleaseOutcome.Downloaded => Install(fetch.Value!, output, fetch.Version),
			ReleaseOutcome.UpToDate => UpToDate(),
			ReleaseOutcome.Missing => new ReleaseDownload(false, Message.Of(MessageCode.NoReleaseData)),
			_ => new ReleaseDownload(false, fetch.CouldNotDownload(asset)),
		};
	}

	private static (string Path, int Characters) Stage(byte[] bytes, string output)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
		var temporary = output + ".download";

		try
		{
			File.WriteAllBytes(temporary, bytes);
			return (temporary, FixerDataStore.Load(temporary).Characters.Count);
		}
		catch
		{
			File.Delete(temporary);
			throw;
		}
	}

	private static ReleaseDownload UpToDate() => new(true, Message.Of(MessageCode.UpdateUpToDate, "fixer data"));

	private static ReleaseDownload Install((string Path, int Characters) staged, string output, string? version)
	{
		try
		{
			File.Move(staged.Path, output, overwrite: true);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			File.Delete(staged.Path);
			var failure = Message.Of(MessageCode.CouldNotDownload, FixerDataStore.DefaultFileName);
			return new ReleaseDownload(false, failure with { Cause = Message.From(exception) });
		}

		var success = version is null
			? Message.Of(MessageCode.FixerDataDownloadedLatest, staged.Characters)
			: Message.Of(MessageCode.FixerDataDownloaded, staged.Characters, version);
		return new ReleaseDownload(true, success, Changed: true);
	}
}
