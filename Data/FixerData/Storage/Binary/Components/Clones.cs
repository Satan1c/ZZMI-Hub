using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Components;

internal static class Clones
{
	public static PartSnapshot StructureOf(PartSnapshot part) => new() { Class = part.Class, Classified = part.Classified, FirstIndex = part.FirstIndex, IndexCount = part.IndexCount };

	public static TextureSlot Of(TextureSlot texture) => new() { Slot = texture.Slot, Extension = texture.Extension, Hash = texture.Hash };

	public static LayoutSet Of(LayoutSet layouts) => new() { Position = [.. layouts.Position], Blend = [.. layouts.Blend], Texcoord = [.. layouts.Texcoord] };
}
