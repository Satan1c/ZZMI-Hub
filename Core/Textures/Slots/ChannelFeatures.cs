namespace ZZMI_Hub.Core.Textures.Slots;

public sealed record ChannelFeatures(double Mean, double FullShare, double ZeroShare, double TopValuesShare)
{
	public double BinaryShare => FullShare + ZeroShare;
}
