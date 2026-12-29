using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Core.Lsp.Highlighting;

internal readonly record struct PinnedFile(string Name, string Url, string Sha256)
{
	public async Task<string> Download(HttpClient client, string cacheFolder, CancellationToken cancel)
	{
		var target = Path.Combine(cacheFolder, Name);
		if (ReleaseChecksum.FileMatches(target, Sha256))
			return target;

		var address = new Uri(Url);
		using var response = await GitHubApi.Send(client, address, null, null, cancel);
		GitHubApi.EnsureSuccess(response, Name);

		var bytes = await response.Content.ReadAsByteArrayAsync(cancel);
		if (ReleaseChecksum.Of(bytes) != Sha256)
			throw new MessageException(MessageCode.LspChecksumMismatch, Name);

		Directory.CreateDirectory(cacheFolder);
		var temporary = Path.Combine(cacheFolder, Path.GetRandomFileName());

		try
		{
			await File.WriteAllBytesAsync(temporary, bytes, cancel);
			File.Move(temporary, target, overwrite: true);
		}
		finally
		{
			File.Delete(temporary);
		}

		return target;
	}

	public async Task<byte[]> Load(HttpClient client, string cacheFolder, CancellationToken cancel) =>
		await File.ReadAllBytesAsync(await Download(client, cacheFolder, cancel), cancel);
}
