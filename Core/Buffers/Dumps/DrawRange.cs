namespace ZZMI_Hub.Core.Buffers.Dumps;

public readonly record struct DrawRange(int FirstIndex, int IndexCount)
{
	public long End => (long)FirstIndex + IndexCount;
}
