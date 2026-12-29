using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.LodOverrides.Levels;

internal sealed class Inis(ModContext main, string step, IReadOnlyList<ModContext> siblings)
{
	private readonly Dictionary<int, ModContext> _created = [];

	public IEnumerable<ModContext> Created => _created.Values;

	public void Write(FixerIndex index)
	{
		var filled = _created.Where(c => c.Value.Ini.Sections.Count > 0).OrderBy(c => c.Key).ToList();
		if (filled.Count == 0)
			return;

		AddNamespace();
		foreach (var (level, created) in filled)
			WriteFile(index, level, created);
	}

	public bool IsFileOf(ModContext sibling, int level) => sibling.IniPath.Equals(PathOf(level), StringComparison.OrdinalIgnoreCase);

	public ModContext? Open(int level)
	{
		var path = PathOf(level);
		if (siblings.FirstOrDefault(s => IsFileOf(s, level)) is { } sibling)
			return sibling;

		if (main.Files.Exists(path))
		{
			var file = Path.GetFileName(path);
			main.Report.Warning(step, new ReportSubject(file), MessageCode.LodIniNameTaken, file, level);
			return null;
		}

		return _created[level] = Create(path);
	}

	private ModContext Create(string path)
	{
		var ini = new IniDocument { Path = path, NewLine = main.Ini.NewLine, HasByteOrderMark = main.Ini.HasByteOrderMark };
		ini.Preamble.Add(new IniEntry("namespace", NamespaceOf(main)));
		ini.Preamble.Add(new IniBlank());

		return new ModContext(main.Workspace, path, ini);
	}

	private void WriteFile(FixerIndex index, int level, ModContext created)
	{
		SharedHashPriority.Apply(created, index, step);
		main.Files.Write(created.IniPath, created.Ini.ToBytes(main.IniWriting));

		main.Report.Change(step, new ReportSubject(Path.GetFileName(created.IniPath)), MessageCode.LodIniCreated, level);
		foreach (var entry in created.Report.Entries)
			main.Report.Add(entry);
	}

	private void AddNamespace()
	{
		if (main.Ini.Namespace is not null)
			return;

		var name = NamespaceOf(main);
		main.Ini.Preamble.Insert(0, new IniEntry("namespace", name));
		if (main.Ini.Preamble.Count == 1)
			main.Ini.Preamble.Add(new IniBlank());

		main.IniEdited(step, null, MessageCode.NamespaceAdded, name);
	}

	private string PathOf(int level) => main.Resolve($"{Path.GetFileNameWithoutExtension(main.IniPath)} LoD{level}.ini");

	private static string NamespaceOf(ModContext main) => main.Ini.Namespace ?? Path.GetFileNameWithoutExtension(main.IniPath);
}
