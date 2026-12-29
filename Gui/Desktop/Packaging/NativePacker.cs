#nullable disable

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace ZZMI_Hub.Gui.Packaging;

public static class NativePacker
{
	private const int FatMagic = unchecked((int)0xCAFEBABE);
	private const int CpuArm64 = 0x0100000C;
	private const int CpuX64 = 0x01000007;

	public static byte[] KeepSlice(byte[] file, string cpu)
	{
		var wanted = cpu == "arm64" ? CpuArm64 : cpu == "x64" ? CpuX64 : 0;
		if (wanted == 0 || file.Length < 8 || BigEndian(file, 0) != FatMagic)
			return file;

		for (var i = 0; i < BigEndian(file, 4); i++)
		{
			var entry = 8 + i * 20;
			if (BigEndian(file, entry) != wanted)
				continue;

			var slice = new byte[BigEndian(file, entry + 12)];
			Array.Copy(file, BigEndian(file, entry + 8), slice, 0, slice.Length);
			return slice;
		}

		return file;
	}

	public static byte[] Compress(byte[] bytes)
	{
		// The task is compiled without a reference to BrotliStream; (CompressionLevel)3 is SmallestSize.
		var output = new MemoryStream();
		var type = Type.GetType("System.IO.Compression.BrotliStream, System.IO.Compression.Brotli", throwOnError: true);
		using (var brotli = (Stream)Activator.CreateInstance(type, output, (CompressionLevel)3, true))
			brotli.Write(bytes, 0, bytes.Length);

		return output.ToArray();
	}

	private static int BigEndian(byte[] bytes, int offset) =>
		(bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
}

public sealed class CompressNatives : Task
{
	[Required]
	public ITaskItem[] Files { get; set; }

	[Required]
	public string OutputFolder { get; set; }

	public string MacCpu { get; set; }

	[Output]
	public ITaskItem[] Compressed { get; set; }

	public override bool Execute()
	{
		Directory.CreateDirectory(OutputFolder);
		var compressed = new List<ITaskItem>();

		foreach (var file in Files)
		{
			var name = Path.GetFileName(file.ItemSpec);
			var target = Path.Combine(OutputFolder, name + ".br");
			if (!File.Exists(target) || File.GetLastWriteTimeUtc(target) < File.GetLastWriteTimeUtc(file.ItemSpec))
				File.WriteAllBytes(target, NativePacker.Compress(NativePacker.KeepSlice(File.ReadAllBytes(file.ItemSpec), MacCpu)));

			var item = new TaskItem(target);
			item.SetMetadata("LogicalName", "native/" + name + ".br");
			// MSBuild would take the .so in libSkiaSharp.so.br for a culture and make a satellite assembly.
			item.SetMetadata("WithCulture", "false");
			compressed.Add(item);
		}

		Compressed = compressed.ToArray();
		return true;
	}
}
