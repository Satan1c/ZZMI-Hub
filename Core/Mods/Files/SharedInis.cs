using System.Collections.Concurrent;
using System.Text;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Files;

internal sealed class SharedInis(Func<string, byte[]> read)
{
	private const int MaxMegabytes = 64;

	private readonly ConcurrentDictionary<string, Lazy<SharedIni>> _inis = new(ModFiles.PathComparer);

	public SharedIni Open(string path) => _inis.GetOrAdd(path, path => new Lazy<SharedIni>(() => Load(path))).Value;

	public void Forget(string path) => _inis.TryRemove(path, out _);

	public void Clear() => _inis.Clear();

	private SharedIni Load(string path)
	{
		if (FileStamp.Of(path).Length > MaxMegabytes * 1024L * 1024)
			throw new MessageException(MessageCode.TooLarge, Path.GetFileName(path), MaxMegabytes);

		return new SharedIni(path, read(path));
	}
}

internal sealed class SharedIni(string path, byte[] bytes)
{
	private readonly Lazy<IniDocument> _document = new(() =>
		IniEncoding.IsUtf16(bytes) ? IniDocument.Parse(IniEncoding.DecodeUtf16(bytes), path) : IniDocument.FromBytes(bytes, path));

	public bool IsUtf16 { get; } = IniEncoding.IsUtf16(bytes);

	public bool IsPlainAscii { get; } = Ascii.IsValid(bytes) && !bytes.Contains((byte)0);

	public IniDocument Document => _document.Value;
}
