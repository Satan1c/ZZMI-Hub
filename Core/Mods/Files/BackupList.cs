using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Files;

internal sealed class BackupList
{
	public const string FileName = "zzmi-hub-backups.txt";

	private const string End = "end";

	private readonly Lazy<InstallationId> _installation;
	private readonly Dictionary<string, FileStamp?> _changed = new(ModFiles.PathComparer);
	private readonly Dictionary<string, List<Creation>> _created = new(ModFiles.PathComparer);
	private readonly List<string> _rejected = [];
	private bool _isStored;

	private BackupList(string folder, Lazy<InstallationId> installation)
	{
		Path = System.IO.Path.Combine(folder, FileName);
		_installation = installation;
	}

	public string Path { get; }

	public Message? ReadFailure { get; private set; }

	public bool IsDamaged { get; private set; }

	public IReadOnlyList<string> Names => [.. _changed.Keys, .. CreatedNames];

	public IEnumerable<string> ChangedNames => _changed.Keys;

	public IReadOnlyList<string> CreatedNames => [.. _created.Where(file => file.Value.TrueForAll(IsOwn)).Select(file => file.Key)];

	public IEnumerable<string> ChangedWithoutBackup =>
		_changed
			.Where(file => PathOf(file.Key) is var path && !BackupStore.HasBackup(path) && file.Value != FileStamp.Of(path))
			.Select(file => file.Key);

	public IReadOnlyList<string> Rejected => _rejected;

	public bool EndsWithRestore => _isStored && (_created.Count == 0 || Names.Count > 0);

	public static BackupList Open(string folder, Lazy<InstallationId> installation)
	{
		var list = new BackupList(folder, installation);
		if (list.ReadLines() is { } lines)
			list.AddLines(lines);

		return list;
	}

	public bool IsAsCreated(string name) =>
		_created.TryGetValue(name, out var creations) && PathOf(name) is var path && !RealPath.IsLink(path) && creations.Contains(Own(FileStamp.Of(path)));

	public bool IsNotedAsChanged(string name) => _changed.TryGetValue(name, out var original) && original == OriginalOf(name);

	public bool NoteChanged(params IReadOnlyList<string> names)
	{
		var news = names.Where(name => !IsNotedAsChanged(name)).ToList();

		foreach (var name in news)
			NoteChanged(name, OriginalOf(name));

		return news.Count > 0;
	}

	public bool NoteAsOriginal(string name)
	{
		if (!_changed.ContainsKey(name) || !File.Exists(PathOf(name)))
			return false;

		NoteChanged(name, FileStamp.Of(PathOf(name)));
		return true;
	}

	public void NoteCreated(string name, FileStamp stamp)
	{
		_changed.Remove(name);
		_created[name] = [Own(stamp)];
	}

	public void NoteCreatedAgain(string name, FileStamp stamp) => _created[name] = [Own(FileStamp.Of(PathOf(name))), Own(stamp)];

	public bool Remove(string name) => _changed.Remove(name) || _created.Remove(name);

	public void Save()
	{
		if (_changed.Count == 0 && _created.Count == 0)
		{
			Delete();
			return;
		}

		// The list may be a link that came with the mod, and writing through it would change a file elsewhere.
		if (RealPath.IsLink(Path))
			File.Delete(Path);

		AtomicFile.Write(Path, temporary => File.WriteAllLines(temporary, Entries().Select(entry => entry.ToLine()).Append(End)));
		_isStored = true;
		IsDamaged = false;
	}

	public void Rehearse()
	{
		if (_isStored)
		{
			// On macOS, a copy of a locked file is locked as well and could not be removed.
			AtomicFile.Write(Path, temporary => File.WriteAllBytes(temporary, File.ReadAllBytes(Path)));
			return;
		}

		var path = RealPath.IsLink(Path) ? $"{Path}.{System.IO.Path.GetRandomFileName()}" : Path;

		AtomicFile.Write(path, temporary => File.WriteAllLines(temporary, [End]));
		AtomicFile.Delete(path);
	}

	public void Finish()
	{
		if (!EndsWithRestore)
			return;

		foreach (var name in Names)
			Remove(name);

		Save();
	}

	private void Delete()
	{
		if (_isStored)
			AtomicFile.Delete(Path);

		_isStored = false;
		IsDamaged = false;
	}

	private void NoteChanged(string name, FileStamp? original)
	{
		_created.Remove(name);
		_changed[name] = original;
	}

	private FileStamp OriginalOf(string name) =>
		PathOf(name) is var path && BackupStore.HasBackup(path) ? FileStamp.Of(path + BackupStore.Extension) : FileStamp.Of(path);

	private string PathOf(string name) => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path)!, name);

	private Creation Own(FileStamp stamp) => new(_installation.Value.Value, stamp);

	private bool IsOwn(Creation creation) => creation.Installation == _installation.Value.Value;

	private string[]? ReadLines()
	{
		try
		{
			return File.Exists(Path) && !RealPath.IsLink(Path) ? File.ReadAllLines(Path) : null;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			ReadFailure = Message.Of(MessageCode.CouldNotRead, Path).Because(Message.From(exception));
			return null;
		}
	}

	private void AddLines(string[] lines)
	{
		var isWhole = lines is [.., End];
		var entries = lines.SkipLast(isWhole ? 1 : 0).Select(BackupEntry.Parse).ToList();

		_isStored = true;
		IsDamaged = !isWhole || entries.Contains(null);

		foreach (var entry in entries.OfType<BackupEntry>())
			Add(entry);

		if (IsDamaged)
			_created.Clear();
	}

	private void Add(BackupEntry entry)
	{
		if (ListedName.Read(entry.Name) is not { } name)
			_rejected.Add(entry.Name);
		else if (entry.Creation is not { } creation)
			NoteChanged(name, entry.Original);
		else if (_created.TryGetValue(name, out var creations))
			creations.Add(creation);
		else if (!_changed.ContainsKey(name))
			_created[name] = [creation];
	}

	private IEnumerable<BackupEntry> Entries() =>
	[
		.. _changed.Select(file => new BackupEntry(ListedName.Of(file.Key), null, file.Value)),
		.. _created.SelectMany(file => file.Value.Select(creation => new BackupEntry(ListedName.Of(file.Key), creation))),
	];
}
