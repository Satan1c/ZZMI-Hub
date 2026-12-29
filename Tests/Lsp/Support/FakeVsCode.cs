using System.Text.RegularExpressions;

namespace ZZMI_Hub.Tests.Lsp.Support;

internal sealed partial class FakeVsCode(string extensionsFolder)
{
	private const string Highlighting = "AGMG.migoto-ini";
	private const string Client = "xxmi-lang.xxmi-lang";

	private readonly Dictionary<string, string> _extensions = [];

	public string? Refused { get; set; }

	public string? Version(string extension) => _extensions.GetValueOrDefault(extension);

	public void Install(string extension, string version, string packageJson)
	{
		_extensions[extension] = version;

		var folder = Directory.CreateDirectory(Path.Combine(extensionsFolder, $"{extension.ToLowerInvariant()}-{version}"));
		File.WriteAllText(Path.Combine(folder.FullName, "package.json"), packageJson);
	}

	public ProgramAnswer Answer(IReadOnlyList<string> arguments, byte[] input) => arguments switch
	{
		["--version"] => new ProgramAnswer(0, "1.120.0"),
		["--list-extensions", "--show-versions"] => new ProgramAnswer(0, string.Concat(_extensions.Select(e => $"{e.Key}@{e.Value}\n"))),
		["--install-extension", var file, ..] => Install(file),
		_ => new ProgramAnswer(1, Error: "Unknown option."),
	};

	private ProgramAnswer Install(string file)
	{
		var name = Path.GetFileName(file);
		if (!File.Exists(file) || Refused is { } refused && name.StartsWith(refused, StringComparison.Ordinal))
			return new ProgramAnswer(1, Error: $"Cannot install {name}.");

		var version = FileVersion().Match(name).Groups[1].Value;
		if (name.StartsWith("migoto-ini", StringComparison.Ordinal))
			Install(Highlighting, version, """{ "contributes": { "grammars": [{ "language": "migoto", "scopeName": "source.migoto" }] } }""");
		else
			Install(Client, version, "{}");

		return ProgramAnswer.Ok;
	}

	[GeneratedRegex(@"-(\d+\.\d+\.\d+)\.vsix$")]
	private static partial Regex FileVersion();
}
