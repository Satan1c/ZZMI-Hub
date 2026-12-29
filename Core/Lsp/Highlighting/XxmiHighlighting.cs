using ZZMI_Hub.Core.Lsp.Runtime;

namespace ZZMI_Hub.Core.Lsp.Highlighting;

internal sealed class XxmiHighlighting(HttpClient client, string sha256 = XxmiHighlighting.Sha256)
{
	public const string Extension = "AGMG.migoto-ini";
	public const string Version = "0.13.1";
	private const string Asset = "migoto-ini-" + Version + ".vsix";
	private const string Sha256 = "9073e9ef411f71ae5e0dfbff60b342f4555027aaf51b9650dcdde6dce4ee0484";
	private const string DownloadUrl = "https://github.com/lupomikti/migoto-vscode/releases/download/v" + Version + "/" + Asset;

	public Task<string> Download(string cacheFolder, CancellationToken cancel) =>
		new PinnedFile(Asset, DownloadUrl, sha256).Download(client, cacheFolder, cancel);
}
