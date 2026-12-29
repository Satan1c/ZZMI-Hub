using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Writing;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Core.Mods.Pipeline;

public sealed class ModContext(ModWorkspace workspace, string iniPath, IniDocument ini)
{
	private IniDocument _ini = ini;
	private readonly Dictionary<Type, object> _features = [];
	private readonly HashSet<ModContext> _editedPeers = [];
	private readonly HashSet<string> _editedInVainBy = new(ModFiles.PathComparer);
	private ModAnalysis? _analysis;
	private ModAnalysis? _namespaceAnalysis;
	private SectionResolver? _sections;
	private NamespaceCache? _namespaceCache;
	private ModContext? _takenOverBy;
	private string? _namesNotedFor;

	public ModWorkspace Workspace { get; } = workspace;

	public string IniPath { get; } = iniPath;

	public string Directory => Path.GetDirectoryName(IniPath)!;

	public string Name => Path.GetRelativePath(Workspace.Root, IniPath);

	internal IniDocument Document => _ini;

	public string? Namespace => _ini.Namespace;

	public IniDocument Ini
	{
		get
		{
			NoteRead();
			return _ini;
		}
	}

	public ModFiles Files => Workspace.Files;

	public ModReport Report { get; } = new();

	public ModAnalysis Analysis => NoteReadThen(_analysis ??= ModAnalysis.Build(Ini, Directory, Files));

	public ModAnalysis NamespaceAnalysis
	{
		get
		{
			NoteReadWithNames();

			return _namespaceAnalysis ??= ModAnalysis.Build(Ini, Directory, Files, ResolveSection);
		}
	}

	public IReadOnlyList<ModContext> NamespaceGroup => Sections.Group;

	public NamespaceCache NamespaceCache
	{
		get
		{
			foreach (var member in Cache.Members)
				member.NoteReadWithNames();

			return Cache;
		}
	}

	internal NamespaceCache Cache => _namespaceCache ??= Workspace.Namespaces.CacheFor(this);

	private SectionResolver Sections => _sections ??= new SectionResolver(this);

	internal IReadOnlyList<ModContext>? Peers { get; private set; }

	public bool IniChanged { get; private set; }

	public bool Skipped { get; private set; }

	public bool Chosen { get; internal set; } = true;

	public bool IsWritten => Chosen && !Skipped;

	internal IReadOnlySet<string> EditedInVainBy => _editedInVainBy;

	public IniWriterOptions IniWriting { get; set; } = new();

	public void IniEdited(string step, ReportSubject? about, MessageCode code, params object?[] args) =>
		IniEdited(step, about, Message.Of(code, args));

	public void IniEdited(string step, ReportSubject? about, Message message)
	{
		IniChanged = true;
		_analysis = null;
		Cache.Invalidate();
		Workspace.NoteEdit(this);
		Report.Add(ReportLevel.Change, step, message, about);

		if (!IsWritten && Files.Running is { } editor)
			_editedInVainBy.Add(editor);
	}

	public void SectionEdited(IniSection section, string step, ReportSubject? about, MessageCode code, params object?[] args)
	{
		var holder = Sections.Holder(section) ?? this;
		if (holder != this)
			_editedPeers.Add(holder);

		holder.IniEdited(step, about, code, args);
	}

	public void IniEditedSilently()
	{
		IniChanged = true;
		_analysis = null;
		Cache.Invalidate();
		Workspace.NoteEdit(this);
	}

	internal void Skip(string step, Message? reason = null)
	{
		if (reason is not null)
			Report.Add(ReportLevel.Error, step, reason);

		Skipped = true;
		Files.Withdraw(IniPath);
	}

	internal void HoldBack(string step, Message reason)
	{
		Report.Add(ReportLevel.Error, step, reason);
		Chosen = false;
	}

	internal void Abandon(string step)
	{
		Skip(step);
		Restore();
		var dropped = new Queue<ModContext>([this]);

		while (dropped.TryDequeue(out var mod))
		{
			foreach (var (other, reason) in mod.TiedTo(failed: this).Where(tie => !tie.Mod.Skipped))
			{
				other.Skip(step, reason);
				other.Restore();
				dropped.Enqueue(other);
			}
		}
	}

	internal bool TryTakeOver(ModContext ahead)
	{
		if (Skipped || IsTouched || !HasNamespaceOf(ahead) || !Workspace.AnswersStillHold(this, ahead) || !Files.TryTakeOver(ahead.Files, IniPath))
			return false;

		_ini = ahead._ini;
		IniWriting = ahead.IniWriting;
		_sections = null;
		ahead._takenOverBy = this;

		foreach (var (type, feature) in ahead._features)
			_features[type] = feature;

		foreach (var entry in ahead.Report.Entries)
			Report.Add(entry);

		if (ahead.IniChanged)
			IniEditedSilently();
		else if (Workspace.HasNamespaceIndex || ahead.Workspace.HasNamespaceIndex)
			Cache.Invalidate();

		(_analysis, _namespaceAnalysis) = (ahead._analysis, ahead._namespaceAnalysis);
		if (ahead._namespaceCache is { } cache)
			Cache.TakeOver(cache);

		return true;
	}

	private bool IsTouched => IniChanged || _features.Count > 0 || Report.Entries.Count > 0;

	private bool HasNamespaceOf(ModContext ahead) =>
		Namespace is not { } space
			? ahead.Namespace is null
			: space.Equals(ahead.Namespace, StringComparison.OrdinalIgnoreCase) && !Workspace.IsShared(space);

	internal ModContext AsOnDisk() => new(Workspace, IniPath, DocumentOnDisk());

	private IniDocument DocumentOnDisk() => Files.Inis.Open(IniPath).Document.Copy();

	private void Restore()
	{
		var edited = _ini.Namespace;
		_ini = DocumentOnDisk();
		IniChanged = false;
		_analysis = null;
		Cache.Invalidate();
		Workspace.NoteEdit(this);

		if (!string.Equals(edited, _ini.Namespace, StringComparison.OrdinalIgnoreCase))
			Workspace.NamespacesChanged();
	}

	internal void ForgetNamespace() => (_sections, _namespaceCache, _namespaceAnalysis) = (null, null, null);

	private void NoteRead()
	{
		if (Peers is null && IniChanged)
			Files.NoteRead(IniPath);
	}

	private void NoteReadWithNames()
	{
		NoteRead();

		if (_namesNotedFor == Files.Running)
			return;

		_namesNotedFor = Files.Running;
		foreach (var mod in _sections?.LookedUp ?? [])
			mod.NoteRead();
	}

	private T NoteReadThen<T>(T value)
	{
		NoteRead();
		return value;
	}

	private IEnumerable<(ModContext Mod, Message Reason)> TiedTo(ModContext failed)
	{
		var edited = Message.Of(this == failed ? MessageCode.ModEditedByFailedMod : MessageCode.ModBuiltOnDroppedChanges, Name);
		var built = Message.Of(MessageCode.ModBuiltOnDroppedChanges, Name);
		var readers = Files.ReadersOf(IniPath);

		return _editedPeers.Select(peer => (peer, edited))
			.Concat(Workspace.Mods.Where(mod => readers.Contains(mod.IniPath) || mod._editedPeers.Contains(this)).Select(mod => (mod, built)));
	}

	internal void NamespaceAnalysisStale() => (_namespaceAnalysis, _namesNotedFor) = (null, null);

	public T Feature<T>(Func<ModContext, T> create) where T : class
	{
		if (!_features.TryGetValue(typeof(T), out var feature))
			_features[typeof(T)] = feature = create(this);

		return (T)feature;
	}

	public ResolvedSection? ResolveSection(string name) => (_takenOverBy ?? this).Sections.Find(name);

	public ModContext OwnerOf(IniSection section) => Sections.Owner(section);

	public ModContext Copy()
	{
		var copies = NamespaceGroup.Select(mod => new ModContext(Workspace, mod.IniPath, mod.Ini.CopyForPreview())).ToList();
		var cache = new NamespaceCache(copies);

		foreach (var copy in copies)
			(copy.Peers, copy._namespaceCache) = (copies, cache);

		return copies[0];
	}

	public string Resolve(string relativePath) => Files.Resolve(relativePath, Directory);

	public override string ToString() => Name;
}
