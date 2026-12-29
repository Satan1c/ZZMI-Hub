using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Components;

internal readonly record struct HashField(FixerStream Stream, Func<ComponentSnapshot, string?> Get, Action<ComponentSnapshot, string?> Set)
{
	public static readonly HashField[] All =
	[
		new(FixerStream.Ib, c => c.Ib, (c, v) => c.Ib = v ?? ""),
		new(FixerStream.Position, c => c.Position, (c, v) => c.Position = v),
		new(FixerStream.Blend, c => c.Blend, (c, v) => c.Blend = v),
		new(FixerStream.Texcoord, c => c.Texcoord, (c, v) => c.Texcoord = v),
		new(FixerStream.Draw, c => c.Draw, (c, v) => c.Draw = v),
	];
}
