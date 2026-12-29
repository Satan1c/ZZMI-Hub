namespace ZZMI_Hub.Core.Lsp.Xxmi;

public sealed record XxmiInstall(string Version, string ServerPath, string CacheFolder, string VsixPath)
{
	public string EditorsFolder => Path.Combine(CacheFolder, "editors");
}
