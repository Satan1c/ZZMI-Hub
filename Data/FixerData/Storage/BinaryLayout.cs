namespace ZZMI_Hub.Data.FixerData.Storage;

internal static class BinaryLayout
{
	public static ReadOnlySpan<byte> Magic => "ZZFD"u8;

	public const byte Version = 7;
	public const byte LastWithoutShared = 5;
	public const byte LastWithoutTraits = 6;
	public const byte LastDevVersion = 4;

	public const int ShareScale = 10_000;

	public static int HeaderLength => Magic.Length + 1;
}
