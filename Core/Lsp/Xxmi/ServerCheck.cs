using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Xxmi;

public sealed record ServerCheck(bool Working, Message Message);
