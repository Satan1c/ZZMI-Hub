using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Components;

internal static class PartClasses
{
	private const char First = 'A';
	private const char Last = 'Z';

	public static int Offset(string partClass) =>
		partClass.Length == 1 && partClass[0] is >= First and <= Last ? partClass[0] - First : throw Unstorable.Because("part class", partClass);

	public static string FromOffset(long offset) =>
		offset is >= 0 and <= Last - First ? ((char)(First + offset)).ToString() : throw ByteCursor.Corrupt("A part class in the fixer data is not a letter.");
}
