using System.Buffers.Binary;
using System.Text;

namespace ZZMI_Hub.Tests.Themes.Support;

internal static class ZipSizes
{
	private static readonly (int UnpackedSizeOffset, int NameOffset) LocalHeader = (22, 30);
	private static readonly (int UnpackedSizeOffset, int NameOffset) CentralHeader = (24, 46);

	public static byte[] Claim(byte[] zip, string entry, int size)
	{
		var name = Encoding.UTF8.GetBytes(entry);
		var local = zip.AsSpan().IndexOf(name);
		var central = zip.AsSpan().LastIndexOf(name);

		foreach (var (at, header) in new[] { (local, LocalHeader), (central, CentralHeader) })
			BinaryPrimitives.WriteInt32LittleEndian(zip.AsSpan(at - header.NameOffset + header.UnpackedSizeOffset), size);

		return zip;
	}
}
