using System.IO.Enumeration;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;

namespace ZZMI_Hub.Core.Mods.Install;

public sealed partial class LoaderInstall
{
	public const string MainIni = "d3dx.ini";

	private readonly HashSet<string> _sections = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _namespaces = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, InstalledVariable> _variables = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<IniDocument> _inis = [];
	private readonly HashSet<string> _seen = new(StringComparer.OrdinalIgnoreCase);
	private readonly Queue<(IniSection Include, string Folder)> _includes = [];
	private List<string> _excluded = [];
	private readonly ModFiles _files;
	private readonly List<(string Path, Message Problem)> _unread = [];

	private LoaderInstall(string root, ModFiles files)
	{
		Root = root;
		_files = files;
	}

	public string Root { get; }

	public IReadOnlyList<(string Path, Message Problem)> Unread => _unread;

	public static LoaderInstall? Find(string path) => Find(path, new ModFiles(path), null);

	internal static LoaderInstall? Find(string path, ModFiles files, string? stopFolder)
	{
		var stop = stopFolder is null ? null : Path.TrimEndingDirectorySeparator(Path.GetFullPath(stopFolder));

		for (var folder = new DirectoryInfo(Path.GetFullPath(path)); folder is not null; folder = folder.Parent)
		{
			if (File.Exists(Path.Combine(folder.FullName, MainIni)))
				return Load(folder.FullName, files);

			if (Path.TrimEndingDirectorySeparator(folder.FullName) == stop)
				break;
		}

		return null;
	}

	public static LoaderInstall Load(string root) => Load(root, new ModFiles(root));

	private static LoaderInstall Load(string root, ModFiles files)
	{
		var install = new LoaderInstall(root, files);
		var path = Path.Combine(root, MainIni);
		var main = install.LoadFile(path);
		install._inis.Add(main);
		install._excluded =
		[
			.. main.Sections.Where(s => s.Is("Include")).SelectMany(s => s.Body.OfType<IniEntry>()).Where(e => e.Is("exclude_recursive")).Select(e => Glob(e.ValueCode)),
		];

		install.Index(main, path, "");
		install.Queue(main, "");
		while (install._includes.TryDequeue(out var include))
			install.Follow(include.Include, include.Folder);

		return install;
	}

	public string NamespaceOf(string iniPath, IniDocument ini) => ini.Namespace ?? Relative(iniPath);

	public bool Defines(string space) => _namespaces.Contains(space);

	public IEnumerable<IniDocument> InNamespace(string space) =>
		_inis.Where(ini => space.Equals(ini.Namespace, StringComparison.OrdinalIgnoreCase)).Select(ini => ini.Copy());

	public ResolvedName Resolve(string name, string ownNamespace)
	{
		if (Qualified(name, ownNamespace) is { } own && _sections.Contains(own) || _sections.Contains(name))
			return new ResolvedName(NameResolution.Defined);

		var rest = IniSectionKinds.Prefix(name) is { } prefix ? name[prefix.Length..] : "";
		var last = rest.LastIndexOf('\\');
		if (!rest.StartsWith('\\') || last == 0)
			return new ResolvedName(NameResolution.Undefined);

		return NotFoundIn(rest[1..last]);
	}

	public ResolvedName ResolveVariable(string name, string ownNamespace)
	{
		if (Declaration(name, ownNamespace) is not null)
			return new ResolvedName(NameResolution.Defined);

		if (!name.StartsWith(@"$\", StringComparison.Ordinal))
			return new ResolvedName(NameResolution.Undefined);

		return NotFoundIn(name[2..name.LastIndexOf('\\')]);
	}

	private ResolvedName NotFoundIn(string space) => new(
		_unread.Count > 0 ? NameResolution.Unknown
		: _namespaces.Contains(space) ? NameResolution.NotInNamespace
		: NameResolution.NamespaceMissing, space);

	public InstalledVariable? Declaration(string name, string ownNamespace)
	{
		if (!name.StartsWith(@"$\", StringComparison.Ordinal) && ownNamespace.Length > 0
			&& _variables.TryGetValue($"$\\{ownNamespace}\\{name[1..]}", out var own))
			return own;

		return _variables.GetValueOrDefault(name);
	}

	private void Follow(IniSection include, string folder)
	{
		foreach (var entry in include.Body.OfType<IniEntry>())
		{
			var relative = folder + entry.ValueCode.Trim().Trim('"');
			if (!_seen.Add(relative))
				continue;

			if (entry.Is("include"))
				Read(relative);
			else if (entry.Is("include_recursive"))
				ReadFolder(relative);
		}
	}

	private IniDocument LoadFile(string path)
	{
		try
		{
			var ini = _files.Inis.Open(path);

			return ini.IsUtf16 ? throw new MessageException(MessageCode.IniInUtf16) : ini.Document;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or MessageException)
		{
			throw new MessageException(CouldNotRead(path, exception));
		}
	}

	private IniDocument? LoadFileOrSkip(string path)
	{
		try
		{
			return LoadFile(path);
		}
		catch (MessageException exception)
		{
			// XXMI finds nothing in a UTF-16 file, so skipping the file hides no name.
			if (exception.Payload.Cause?.Code != MessageCode.IniInUtf16)
				_unread.Add((path, exception.Payload));

			return null;
		}
	}

	private void NoteUnread(string path, Exception exception) => _unread.Add((path, CouldNotRead(path, exception)));

	private static Message CouldNotRead(string path, Exception exception) =>
		Message.Of(MessageCode.CouldNotRead, path).Because(Message.From(exception));

	private void Read(string relative)
	{
		if (Locate(relative) is not { } path || !File.Exists(path))
			return;

		if (LoadFileOrSkip(path) is not { } ini)
			return;

		_inis.Add(ini);
		Index(ini, path, ini.Namespace ?? relative);
		Queue(ini, relative[..(relative.LastIndexOf('\\') + 1)]);
	}

	private void ReadFolder(string relative) => DepthFirst.Run(relative, ReadFiles);

	private IEnumerable<string> ReadFiles(string relative)
	{
		if (Locate(relative) is not { } path || !Directory.Exists(path))
			return [];

		var entries = EntriesOf(path);

		// XXMI compares the extension exactly, so a file named MOD.INI is not loaded.
		foreach (var file in entries.OfType<FileInfo>().Where(f => f.Name.EndsWith(".ini", StringComparison.Ordinal)))
			Read($"{relative}\\{file.Name}");

		return entries.OfType<DirectoryInfo>().Select(folder => $"{relative}\\{folder.Name}");
	}

	private string? Locate(string relative)
	{
		try
		{
			return _files.Resolve(relative, Root);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
		{
			NoteUnread(Path.Combine(Root, relative.Replace('\\', Path.DirectorySeparatorChar)), exception);
			return null;
		}
	}

	private List<FileSystemInfo> EntriesOf(string path)
	{
		try
		{
			return
			[
				.. new DirectoryInfo(path).EnumerateFileSystemInfos()
					.Where(e => !_excluded.Any(pattern => Matches(pattern, e.Name)))
					.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase),
			];
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			NoteUnread(path, exception);
			return [];
		}
	}

	private void Queue(IniDocument ini, string folder)
	{
		foreach (var include in ini.OfKind(IniSectionKind.Include))
			_includes.Enqueue((include, folder));
	}

	private void Index(IniDocument ini, string path, string ns)
	{
		if (ns.Length > 0)
			_namespaces.Add(ns);

		foreach (var section in ini.Sections)
			_sections.Add(Qualified(section.Name, ns) ?? section.Name);

		IndexVariables(ini, path, ns);
	}

	private void IndexVariables(IniDocument ini, string path, string ns)
	{
		var globals = ini.Variables().Where(v => v.Role == VariableRole.Global).ToList();
		if (globals.Count == 0)
			return;

		var file = Relative(path).Replace('\\', '/');
		var states = new Lazy<IReadOnlyDictionary<string, IReadOnlyList<string>>>(() => VariableStates.All(ini.Walk().ToList()));
		foreach (var global in globals)
		{
			var key = ns.Length > 0 ? $"$\\{ns}\\{global.Name[1..]}" : global.Name;
			var values = new Lazy<IReadOnlyList<string>>(() => states.Value.GetValueOrDefault(global.Name, []));
			_variables.TryAdd(key, new InstalledVariable(global.Persistent, global.Locked, file, global.Line, values));
		}
	}

	private static string? Qualified(string name, string ns) =>
		ns.Length > 0 && IniSectionKinds.Prefix(name) is { } prefix ? $"{prefix}\\{ns}\\{name[prefix.Length..]}" : null;

	private string Relative(string path) => Path.GetRelativePath(Root, path).Replace(Path.DirectorySeparatorChar, '\\');

	internal static string Glob(string pattern) =>
		// MatchesSimpleExpression treats \ as an escape character.
		pattern.Trim().Replace(@"\", @"\\", StringComparison.Ordinal);

	internal static bool Matches(string glob, string name) => FileSystemName.MatchesSimpleExpression(glob, name, ignoreCase: true);
}
