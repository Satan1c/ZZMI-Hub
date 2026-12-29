using System.Text.Json.Serialization;
using ZZMI_Hub.Data.FixerData.Storage;

namespace ZZMI_Hub.Data.FixerData.Model;

public sealed record TextureTraits
{
	[JsonConverter(typeof(DhashConverter))]
	public ulong? Dhash { get; init => field = value is 0 ? null : value; }

	public string? Format { get; init; }
}
