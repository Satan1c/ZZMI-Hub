using System.Runtime.InteropServices;
using System.Text;

namespace ZZMI_Hub.Native;

internal static unsafe class Utf8
{
	public static string Read(byte* text) => Marshal.PtrToStringUTF8((nint)text) ?? "";

	public static byte* Allocate(string text)
	{
		var length = Encoding.UTF8.GetByteCount(text);
		var buffer = (byte*)NativeMemory.Alloc((nuint)length + 1);
		Encoding.UTF8.GetBytes(text, new Span<byte>(buffer, length));
		buffer[length] = 0;
		return buffer;
	}
}
