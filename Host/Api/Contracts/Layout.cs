using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Tools;

namespace ZZMI_Hub.Host.Api.Contracts;

public sealed record ApiLayoutRequest(string Path, string Resource, BufferKind Kind, string? DataPath = null);

public sealed record ApiLayoutSuggestion(string From, string To, ApiMessage Reason)
{
	public ApiMessage? Error { get; init; }

	public static ApiLayoutSuggestion Failed(Message error) => new("", "", ApiMessage.From(error)) { Error = ApiMessage.From(error) };
}
