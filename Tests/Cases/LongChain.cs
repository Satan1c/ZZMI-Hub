using System.Text;
using System.Text.RegularExpressions;

namespace ZZMI_Hub.Tests.Cases;

internal sealed partial class LongChain(int links, bool isClosed = false)
{
	private const string List = "CommandListLink";
	private const string Resource = "ResourceLink";

	[GeneratedRegex(@"^\[CommandListLink\d+\]\n(run = CommandListLink\d+\n)?(run = (?<target>.+)\n)?\n|^\[ResourceLink\d+\]\ntype = Buffer\n\n|^\s*ResourceLink\d+ = copy (ResourceLink\d+|(?<target>.+))\n", RegexOptions.Multiline)]
	private static partial Regex LinkRegex();

	[GeneratedRegex(@"\b(CommandList|Resource)Link0\b")]
	private static partial Regex FirstLinkRegex();

	public FileSet InsertCalls(FileSet files, string section) => Edit(files, ini =>
	{
		if (Target(ini, section, "run = ") is not { Success: true } target)
			return ini;

		var lists = Links(List, target.Value, (link, next) => $"[{link}]\n{(isClosed && next == target.Value ? $"run = {List}0\n" : "")}run = {next}\n\n");

		return Before(ini, section, string.Concat(lists), Replace(ini, target, List + 0));
	});

	public FileSet InsertCopies(FileSet files, string section) => Edit(files, ini =>
	{
		if (Target(ini, section, "= copy ") is not { Success: true } target)
			return ini;

		var resources = Links(Resource, target.Value, (link, _) => $"[{link}]\ntype = Buffer\n\n");
		var copies = Links(Resource, target.Value, (link, next) => $"\n\t{link} = copy {next}");

		return Before(ini, section, string.Concat(resources), Replace(ini, target, Resource + 0 + string.Concat(copies.Reverse())));
	});

	public static FileSet Remove(FileSet files)
	{
		var target = files.Values
			.SelectMany(content => LinkRegex().Matches(Encoding.UTF8.GetString(content)))
			.First(link => link.Groups["target"].Success)
			.Groups["target"].Value;

		return Edit(files, ini => FirstLinkRegex().Replace(LinkRegex().Replace(ini, ""), target));
	}

	private static Match Target(string ini, string section, string verb) =>
		Regex.Match(ini, $@"(?<=^\[{section}\]\n([^\[].*\n)*?.*{verb})\S+", RegexOptions.Multiline);

	private IEnumerable<string> Links(string name, string target, Func<string, string, string> text) =>
		Enumerable.Range(0, links).Select(link => text(name + link, link + 1 < links ? name + (link + 1) : target));

	private static string Replace(string ini, Match target, string text) =>
		ini[..target.Index] + text + ini[(target.Index + target.Length)..];

	private static string Before(string ini, string section, string sections, string changed) =>
		changed.Insert(ini.IndexOf($"[{section}]", StringComparison.Ordinal), sections);

	private static FileSet Edit(FileSet files, Func<string, string> edit) =>
		files.With(files
			.Where(file => file.Key.EndsWith(".ini", StringComparison.OrdinalIgnoreCase))
			.Select(file => KeyValuePair.Create(file.Key, Encoding.UTF8.GetBytes(edit(Encoding.UTF8.GetString(file.Value))))));
}
