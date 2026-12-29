using ZZMI_Hub.Core.Files;

namespace ZZMI_Hub.Core.Mods.Files;

internal readonly record struct FileStamp(long Length, DateTime Written)
{
	private static readonly FileStamp Missing = new(-1, default);

	public static FileStamp Of(string path)
	{
		if (!File.Exists(path))
			return Missing;

		var file = new FileInfo(RealPath.IsLink(path) ? RealPath.Of(path) : path);

		return file.Exists ? new FileStamp(file.Length, file.LastWriteTimeUtc) : Missing;
	}
}
