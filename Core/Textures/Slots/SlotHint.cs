namespace ZZMI_Hub.Core.Textures.Slots;

public readonly record struct SlotHint(TextureSlot Slot)
{
	public static readonly SlotHint Unknown = new(TextureSlot.Unknown);
}
