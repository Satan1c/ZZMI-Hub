using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Xxmi;

public sealed record Status(
	string ServerPath, bool Installed, string? InstalledVersion, bool OnPath, string? LatestVersion, Message? Error);
