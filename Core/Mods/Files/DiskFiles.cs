using System.Collections.Concurrent;
using ZZMI_Hub.Core.Ini;

namespace ZZMI_Hub.Core.Mods.Files;

internal sealed class DiskFiles
{
	private sealed record Loaded(FileStamp Stamp, byte[] Content);

	private sealed record Comparison(FileStamp Stamp, byte[] Content, bool IsSame);

	private readonly ConcurrentDictionary<string, Lazy<Loaded>> _read = new(ModFiles.PathComparer);
	private readonly ConcurrentDictionary<string, Comparison> _compared = new(ModFiles.PathComparer);

	public DiskFiles() => Inis = new SharedInis(Read);

	public SharedInis Inis { get; }

	public FolderListings Folders { get; } = new();

	public byte[] Read(string path) => _read.GetOrAdd(path, static path => new Lazy<Loaded>(() => Load(path))).Value.Content;

	public bool Holds(string path, byte[] content)
	{
		var stamp = FileStamp.Of(path);
		if (stamp.Length != content.Length)
			return false;

		if (_read.TryGetValue(path, out var read) && read.IsValueCreated && read.Value.Stamp == stamp)
			return read.Value.Content.AsSpan().SequenceEqual(content);

		return HoldsOnDisk(path, stamp, content);
	}

	public void Release(string path)
	{
		_read.TryRemove(path, out _);
		_compared.TryRemove(path, out _);
		Inis.Forget(path);
	}

	public void Clear()
	{
		_read.Clear();
		_compared.Clear();
		Inis.Clear();
		Folders.Clear();
	}

	private bool HoldsOnDisk(string path, FileStamp stamp, byte[] content)
	{
		if (_compared.TryGetValue(path, out var known) && known.Stamp == stamp && known.Content == content)
			return known.IsSame;

		IniEvents.Log.Read(path);
		using var onDisk = File.OpenRead(path);
		using var expected = new MemoryStream(content, writable: false);
		var isSame = ModFiles.SameContent(onDisk, expected);

		_compared[path] = new Comparison(stamp, content, isSame);
		return isSame;
	}

	private static Loaded Load(string path)
	{
		var stamp = FileStamp.Of(path);
		IniEvents.Log.Read(path);

		return new Loaded(stamp, File.ReadAllBytes(path));
	}
}
