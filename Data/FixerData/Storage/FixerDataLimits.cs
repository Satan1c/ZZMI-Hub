namespace ZZMI_Hub.Data.FixerData.Storage;

public static class FixerDataLimits
{
	public const int WarnPercent = 25;
	public const int MaxFileBytes = 8 * 1024 * 1024;
	public const int MaxPayloadBytes = 64 * 1024 * 1024;
	public const long MaxElements = 1_000_000;
}
