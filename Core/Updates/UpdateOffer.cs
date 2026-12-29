namespace ZZMI_Hub.Core.Updates;

public readonly record struct UpdateOffer(string Repository, string Tag, string? Asset)
{
	public string Version => Tag[1..];

	public string Page => $"https://github.com/{Repository}/releases/tag/{Tag}";
}
