using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.IniRewriter.Names.Style;
using ZZMI_Hub.Tools.IniRewriter.Names.Targets;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.IniRewriter.Names;

internal sealed class RenamePlan
{
	private readonly HashSet<string> _taken;
	private readonly NameStyle _style;

	private RenamePlan(NameStyle style, IEnumerable<string> taken)
	{
		_style = style;
		_taken = new HashSet<string>(taken, StringComparer.OrdinalIgnoreCase);
	}

	public List<(IniSection Section, string Name)> Renames { get; } = [];

	public List<IniSection> Unnamed { get; } = [];

	public Dictionary<string, string> Map { get; } = new(StringComparer.OrdinalIgnoreCase);

	public static RenamePlan Build(ModContext mod, ModFingerprint? fingerprint, RenameOptions options, KnownHashes known, IEnumerable<string> taken)
	{
		var plan = new RenamePlan(options.Style, taken);
		var words = WordsFor(mod, fingerprint, options);

		foreach (var (section, prefix) in Candidates(mod.Ini, options, known))
		{
			var rest = section.Name[prefix.Length..];

			if (MessyName.IsMessy(rest, known))
				plan.Add(section, prefix, words.GetValueOrDefault(section), known);
			else
				plan.Register(section, prefix + TextureAliases.Canonical(rest));
		}

		return plan;
	}

	public static List<(IniSection Section, string Prefix)> Candidates(IniDocument ini, RenameOptions options, KnownHashes known) =>
	[
		.. ini.Sections
			.Where(s => ini.Find(s.Name) == s && !s.Name.Contains('\\'))
			.Select(s => (Section: s, Prefix: KindPrefixes.Of(s.Name)))
			.Where(x => x.Prefix is not null && IsEnabled(x.Prefix, options) && NeedsName(x.Section.Name[x.Prefix.Length..], x.Prefix, known))
			.Select(x => (x.Section, x.Prefix!)),
	];

	private static bool NeedsName(string rest, string prefix, KnownHashes known) =>
		MessyName.IsMessy(rest, known) || prefix == KindPrefixes.Resource && TextureAliases.Canonical(rest) is not null;

	private static bool IsEnabled(string prefix, RenameOptions options) => prefix == KindPrefixes.Resource ? options.Resources : options.Sections;

	private static Dictionary<IniSection, NameWords> WordsFor(ModContext mod, ModFingerprint? fingerprint, RenameOptions options)
	{
		var words = new Dictionary<IniSection, NameWords>();

		if (options.Sections && fingerprint is not null)
		{
			foreach (var (section, named) in OverrideNames.Of(fingerprint).Concat(CommandListNames.Of(mod.Ini, fingerprint)))
				words[section] = named;
		}

		foreach (var (section, named) in ResourceNames.Of(mod, fingerprint))
			words[section] = named;

		if (options.Sections)
		{
			foreach (var (section, named) in BoundTextureNames.Of(mod, words))
				words[section] = named;
		}

		return words;
	}

	private void Add(IniSection section, string prefix, NameWords? words, KnownHashes known)
	{
		var name = words is null ? null : Canonical(prefix, NameBuilder.Compose(prefix, words, _style));
		if (name is null || MessyName.IsMessy(name[prefix.Length..], known))
		{
			Unnamed.Add(section);
			return;
		}

		Register(section, name);
	}

	private static string Canonical(string prefix, string name) =>
		prefix == KindPrefixes.Resource ? prefix + (TextureAliases.Canonical(name[prefix.Length..]) ?? name[prefix.Length..]) : name;

	private void Register(IniSection section, string name)
	{
		var unique = name;
		for (var suffix = 2; !_taken.Add(unique); suffix++)
			unique = name + suffix;

		Renames.Add((section, unique));
		Map[section.Name] = unique;
	}
}
