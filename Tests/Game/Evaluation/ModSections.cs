using System.Globalization;
using System.Text;
using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Game.Evaluation;

internal sealed class ModSections
{
	private const string DisabledPrefix = "DISABLED";
	private static readonly string[] Kinds = ["TextureOverride", "CommandList", "CustomShader", "Resource"];

	private readonly List<ModSection> _sections = [];
	private readonly Dictionary<string, ModSection> _byName = new(StringComparer.OrdinalIgnoreCase);

	private ModSections(FileSet files) => Files = files;

	public FileSet Files { get; }

	public IEnumerable<string> Lines => _sections.SelectMany(s => s.Lines);

	public static ModSections Read(FileSet files)
	{
		var mod = new ModSections(files);
		foreach (var (path, content) in files.Where(f => IsLoaded(f.Key)))
			mod.Add(path, Encoding.UTF8.GetString(content).TrimStart('\uFEFF'));

		return mod;
	}

	public IEnumerable<ModSection> Overrides(string? hash) =>
		_sections.Where(s => s.Name.StartsWith("TextureOverride", StringComparison.OrdinalIgnoreCase) && hash is not null && hash.Equals(s.Setting("hash"), StringComparison.OrdinalIgnoreCase))
			.OrderBy(s => int.Parse(s.Setting("match_priority") ?? "0", CultureInfo.InvariantCulture))
			.ThenBy(s => Qualified(s.Name, s.Space), StringComparer.Ordinal);

	public ModSection? Find(string name, string space) => _byName.GetValueOrDefault(Qualified(name, space)) ?? _byName.GetValueOrDefault(name);

	private static bool IsLoaded(string path) =>
		path.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) && !path.Split('/').Any(part => part.StartsWith(DisabledPrefix, StringComparison.OrdinalIgnoreCase));

	private void Add(string path, string text)
	{
		var space = path.Replace('/', '\\');
		var folder = path[..(path.LastIndexOf('/') + 1)];
		List<string>? section = null;

		foreach (var line in text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != ';'))
		{
			if (line[0] == '[')
				Add(new ModSection(line.Trim('[', ']'), space, folder, section = []));
			else if (section is not null)
				section.Add(line);
			else if (line.Split('=', 2, StringSplitOptions.TrimEntries) is ["namespace", var name])
				space = name;
		}
	}

	private void Add(ModSection section)
	{
		_sections.Add(section);
		_byName.TryAdd(Qualified(section.Name, section.Space), section);
	}

	private static string Qualified(string name, string space)
	{
		var kind = Kinds.FirstOrDefault(k => name.StartsWith(k, StringComparison.OrdinalIgnoreCase)) ?? "";

		return $@"{kind}\{space}\{name[kind.Length..]}";
	}
}
