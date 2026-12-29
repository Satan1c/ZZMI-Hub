using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.IniRewriter.Menus;

internal sealed partial class IniItem
{
	private IniItem(IniSection section, ScopedEntry? line)
	{
		Section = section;
		Line = line;
	}

	public IniSection Section { get; }

	public ScopedEntry? Line { get; }

	public string? Declares { get; private set; }

	public HashSet<string> Reads { get; } = new(StringComparer.OrdinalIgnoreCase);

	public HashSet<string> Writes { get; } = new(StringComparer.OrdinalIgnoreCase);

	public HashSet<string> WritesNow { get; } = new(StringComparer.OrdinalIgnoreCase);

	public HashSet<string> Uses { get; } = new(StringComparer.OrdinalIgnoreCase);

	public HashSet<string> Fills { get; } = new(StringComparer.OrdinalIgnoreCase);

	public bool IsFrameLine => Line is not null;

	public bool Draws { get; private set; }

	[GeneratedRegex(@"(?:BuiltIn)?(?:Resource|CommandList|CustomShader)[\w.\\]*", RegexOptions.IgnoreCase)]
	private static partial Regex SectionNameRegex();

	public static List<IniItem> Of(IniDocument ini) =>
	[
		.. ini.Sections.SelectMany(section => IsFrame(section)
			? section.Walk().Select(line => Read(ini, new IniItem(section, line), [line]))
			: [Read(ini, new IniItem(section, null), section.Walk())]),
	];

	private static bool IsFrame(IniSection section) => section.Kind is IniSectionKind.Constants or IniSectionKind.Present;

	private static IniItem Read(IniDocument ini, IniItem item, IEnumerable<ScopedEntry> lines)
	{
		item.Draws = item.Section.Kind == IniSectionKind.CustomShader;
		foreach (var line in lines)
		{
			var entry = line.Entry;
			item.Draws |= entry.Key.StartsWith("draw", StringComparison.OrdinalIgnoreCase);
			if (entry.Modifiers.Contains("global", StringComparer.OrdinalIgnoreCase))
			{
				item.Declares = Own(ini, entry.Key);
				item.Reads.UnionWith(Names(ini, entry.ValueCode));
				continue;
			}

			item.Reads.UnionWith(line.Scope.SelectMany(s => Names(ini, s.Branch.Condition ?? "")));
			item.Reads.UnionWith(Names(ini, entry.ValueCode));
			item.Uses.UnionWith(Sections(ini, entry.ValueCode));

			if (entry.Key.StartsWith('$') && IniVariables.Names(entry.Key).SingleOrDefault() == entry.Key)
				Write(item, entry, Own(ini, entry.Key));
			else if (ini.Find(entry.Key) is { Kind: IniSectionKind.Resource })
				item.Fills.Add(entry.Key);
			else
				item.Reads.UnionWith(Names(ini, entry.Key));
		}

		return item;
	}

	private static void Write(IniItem item, IniEntry entry, string variable)
	{
		item.Writes.Add(variable);
		if (!entry.Modifiers.Contains("post", StringComparer.OrdinalIgnoreCase))
			item.WritesNow.Add(variable);
	}

	internal static IEnumerable<string> Names(IniDocument ini, string text) =>
		IniVariables.Names(text).Select(name => Own(ini, name));

	private static string Own(IniDocument ini, string variable) =>
		ini.Namespace is { Length: > 0 } ns && variable.StartsWith($@"$\{ns}\", StringComparison.OrdinalIgnoreCase)
			? "$" + variable[(ns.Length + 3)..]
			: variable;

	private static IEnumerable<string> Sections(IniDocument ini, string text) =>
		SectionNameRegex().Matches(text).Select(m => m.Value).Where(name => ini.Find(name) is not null);
}
