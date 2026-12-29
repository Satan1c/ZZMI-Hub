using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Host.Api;

public sealed record ApiModsRequest
{
	public string Path { get; set; } = "";

	public bool IncludeDisabled { get; set; }
}

public sealed record ApiModList
{
	public ApiMessage? Error { get; init; }

	public IReadOnlyList<string> Mods { get; init; } = [];

	public static ApiModList Failed(Message error) => new() { Error = ApiMessage.From(error) };
}

internal static class ModListing
{
	public static ApiModList Of(ApiModsRequest request)
	{
		if (!File.Exists(request.Path) && !Directory.Exists(request.Path))
			return ApiModList.Failed(Message.Of(MessageCode.PathMissing, request.Path));

		var full = Path.GetFullPath(request.Path);
		if (File.Exists(full))
			return new ApiModList { Mods = [Path.GetFileName(full)] };

		return new ApiModList { Mods = ModDiscovery.FindInis(full, request.IncludeDisabled).Select(ini => Path.GetRelativePath(full, ini)).ToList() };
	}
}
