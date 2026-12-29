using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Core.Mods.Workspace;

public sealed class ModWorkspace
{
	private const string LoadStep = "load";

	private readonly Lazy<LoaderInstall?> _install;
	private readonly Lazy<ModFolders> _folders;
	private readonly Lazy<PathEndings> _pathEndings;
	private readonly Lazy<UsedNames> _usedNames;
	private readonly OtherMods? _others;
	private readonly Lock _asking = new();
	private readonly HashSet<string> _addedNamespaces = new(StringComparer.OrdinalIgnoreCase);
	private IReadOnlyList<ModContext> _mods = [];
	private HashSet<ModContext> _listed = [];
	private Lazy<NamespaceIndex> _namespaces;

	private ModWorkspace(string root)
	{
		Root = root;
		Files = new ModFiles(root) { IsHeld = new DisabledFiles(this).Contains };
		_install = new Lazy<LoaderInstall?>(() => LoaderInstall.Find(root, Files, null));
		_folders = new Lazy<ModFolders>(() => new ModFolders(_mods));
		_pathEndings = new Lazy<PathEndings>(() => new PathEndings(Mods));
		_usedNames = new Lazy<UsedNames>(() => new UsedNames(Mods));
		_namespaces = NewNamespaceIndex();
	}

	private ModWorkspace(ModWorkspace library, OtherMods others) : this(library.Root)
	{
		IsSingleIni = library.IsSingleIni;
		Files = library.Files.CopyToRunAhead();
		_install = library._install;
		_others = others;
	}

	public string Root { get; }

	public bool IsSingleIni { get; private init; }

	private bool IncludesDisabled { get; init; }

	public IReadOnlyList<string> UnreadFolders { get; private init; } = [];

	public ModFiles Files { get; }

	public LoaderInstall? Install => _install.Value;

	public IEnumerable<Message> UnreadElsewhere =>
		_install is { IsValueCreated: true, Value: { } install }
			? install.Unread.Where(item => !UnreadableReach.IsWithin(Root, item.Path)).Select(item => item.Problem)
			: [];

	public NamespaceIndex Namespaces => _namespaces.Value;

	public ModFolders Folders => _folders.Value;

	public PathEndings PathEndings => _pathEndings.Value;

	public UsedNames UsedNames => _usedNames.Value;

	public IReadOnlyList<ModContext> Mods => _others is null ? _mods : throw _others.Needed();

	public int Workers { get; private init; } = 1;

	public IEnumerable<ModContext> InNamespace(string space)
	{
		_others?.RequireNoneIn(space);

		return _mods.Where(mod => space.Equals(mod.Namespace, StringComparison.OrdinalIgnoreCase));
	}

	public bool IsUsedOutside(ModContext mod, string name) => _others?.Use(mod, name) ?? UsedNames.IsUsedOutside(mod, name);

	public void NoteReadOfAll() => Files.NoteReadOfAll();

	public IReadOnlyList<NamespaceCache> ReadNamespaces()
	{
		NoteReadOfAll();

		return Namespaces.All;
	}

	internal void NoteEdit(ModContext mod)
	{
		if (!_listed.Contains(mod))
			return;

		if (mod.IniChanged)
			Files.NoteChangedIni(mod.IniPath);

		if (_usedNames.IsValueCreated)
			UsedNames.Outdate(mod);

		Namespaces.Outdate(mod.Cache);
	}

	internal void NamespacesChanged()
	{
		_namespaces = NewNamespaceIndex();

		foreach (var mod in _mods)
			mod.ForgetNamespace();
	}

	private Lazy<NamespaceIndex> NewNamespaceIndex() => new(() => new NamespaceIndex(Root, _mods, _others));

	internal ModWorkspace CopyToRunAhead(IReadOnlyList<ModContext> group, IReadOnlySet<string> namespaces)
	{
		var workspace = new ModWorkspace(this, new OtherMods(group, namespaces, IsUsedOutsideWhenLoaded));

		workspace._mods = [.. group.Select(mod => new ModContext(workspace, mod.IniPath, Files.Inis.Open(mod.IniPath).Document.Copy()) { Chosen = mod.Chosen })];
		workspace._listed = [.. workspace._mods];

		return workspace;
	}

	internal IReadOnlyList<ModContext> Loaded => _mods;

	private bool IsUsedOutsideWhenLoaded(ModContext mod, string name)
	{
		lock (_asking)
			return UsedNames.IsUsedOutside(mod, name);
	}

	internal bool AnswersStillHold(ModContext mod, ModContext ahead)
	{
		var others = ahead.Workspace._others!;

		return !others.MissingNamespaces.Overlaps(_addedNamespaces)
			&& others.NamesAsked.All(asked => UsedNames.IsUsedOutside(mod, asked.Name) == asked.IsUsed);
	}

	internal bool NeededOthers => _others is { WereNeeded: true };

	internal void NoteAddedNamespace(string space) => _addedNamespaces.Add(space);

	internal bool IsShared(string space) => HasNamespaceIndex && Namespaces.WasResolvedInto(space);

	internal bool HasNamespaceIndex => _namespaces.IsValueCreated;

	public static ModWorkspace Open(string path, bool includeDisabled = false, int? workers = null)
	{
		var full = Path.GetFullPath(path);
		var isIni = File.Exists(full);
		var root = isIni ? Path.GetDirectoryName(full)! : full;
		var (inis, unread) = isIni ? ([full], []) : ModDiscovery.Find(root, includeDisabled);
		var workspace = new ModWorkspace(root) { IsSingleIni = isIni, IncludesDisabled = includeDisabled, UnreadFolders = unread, Workers = workers ?? Environment.ProcessorCount };

		var loaded = InParallel.Map(inis, workspace.Workers, workspace.Load);
		workspace._mods = [.. loaded.Select(ini => ini.Mod)];
		workspace._listed = [.. workspace._mods];
		workspace.SkipUnreadable([.. loaded.Select(ini => ini.Failure).OfType<FailedFile>()]);

		return workspace;
	}

	internal ModWorkspace Reopen() => Open(IsSingleIni ? _mods[0].IniPath : Root, IncludesDisabled, Workers);

	private (ModContext Mod, FailedFile? Failure) Load(string iniPath)
	{
		try
		{
			var ini = Files.Inis.Open(iniPath);
			var mod = new ModContext(this, iniPath, ini.Document.Copy());

			var problem = ini.IsUtf16 ? Message.Of(MessageCode.IniInUtf16) : UnusableValues.In(ini);

			return (mod, problem is null ? null : new FailedFile(iniPath, problem, IsContentKnown: true));
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or MessageException)
		{
			return (new ModContext(this, iniPath, IniDocument.Parse("", iniPath)), new FailedFile(iniPath, Message.From(exception)));
		}
	}

	private void SkipUnreadable(List<FailedFile> unreadable)
	{
		if (unreadable.Count == 0)
			return;

		foreach (var (mod, file) in new UnreadableReach(this, unreadable).Affected())
			mod.Skip(LoadStep, Message.Of(MessageCode.ModSkippedUnreadable, Path.GetRelativePath(Root, file.Ini)).Because(file.Reason));
	}
}
