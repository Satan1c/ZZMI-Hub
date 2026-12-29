using System.Collections.Frozen;
using ZZMI_Hub.Core.Mods.Tools;

namespace ZZMI_Hub.Cli;

internal sealed class CommandArgs
{
	private static readonly FrozenDictionary<string, string> Aliases = new Dictionary<string, string>
	{
		["-v"] = "verbose",
		["-n"] = "dry-run",
		["-d"] = "data",
		["-o"] = "output",
		["-h"] = "help",
	}.ToFrozenDictionary(EqualityComparer<string>.Default);

	private readonly Dictionary<string, string?> _options = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<string> _mods = [];

	public List<string> Positional { get; } = [];

	public List<string> OptionsBeyond(IEnumerable<string> known) =>
		[.. _options.Keys.Except(known, StringComparer.OrdinalIgnoreCase).Select(name => name.StartsWith('-') ? name : "--" + name)];

	public string Path => Positional.FirstOrDefault() ?? Directory.GetCurrentDirectory();

	public bool Flag(string name) => _options.ContainsKey(name);

	public string? Option(string name) => _options.GetValueOrDefault(name);

	public List<string>? Mods() => _mods.Count == 0 ? null : _mods;

	public List<string> List(string name) =>
		Option(name)?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList() ?? [];

	public ToolSettings ToSettings()
	{
		var settings = new ToolSettings();
		foreach (var (name, value) in _options)
			settings.Set(name, value);

		return settings;
	}

	public static CommandArgs Parse(IReadOnlyList<string> arguments, IReadOnlySet<string> valued)
	{
		var parsed = new CommandArgs();
		for (var i = 0; i < arguments.Count; i++)
		{
			var (name, inline) = OptionName(arguments[i]);
			if (name is null)
			{
				parsed.Positional.Add(arguments[i]);
				continue;
			}

			var takesNext = inline is null && valued.Contains(name) && i + 1 < arguments.Count;
			parsed._options[name] = takesNext ? arguments[++i] : inline;
			if (name.Equals("mod", StringComparison.OrdinalIgnoreCase) && parsed._options[name] is { } mod)
				parsed._mods.Add(mod);
		}

		return parsed;
	}

	private static (string? Name, string? Value) OptionName(string argument)
	{
		if (Aliases.TryGetValue(argument, out var alias))
			return (alias, null);
		if (argument is ['-', not '-', ..])
			return (argument, null);
		if (!argument.StartsWith("--", StringComparison.Ordinal))
			return (null, null);

		var equals = argument.IndexOf('=');
		return equals < 0 ? (argument[2..], null) : (argument[2..equals], argument[(equals + 1)..]);
	}
}
