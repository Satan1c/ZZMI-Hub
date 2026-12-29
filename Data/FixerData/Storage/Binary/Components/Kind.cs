using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Components;

internal readonly record struct Kind(FixerStream Flags, FixerStream Presence)
{
	public static readonly Kind Version = new(FixerStream.VersionFlags, FixerStream.VersionPresence);
	public static readonly Kind Lod = new(FixerStream.LodFlags, FixerStream.LodPresence);
}
