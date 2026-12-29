using System.Text;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Lsp.Support;

internal sealed record SyntaxFile(string Name, byte[] Content)
{
	public string Url => "https://syntax.example/" + Uri.EscapeDataString(Name);

	public string Sha256 => ReleaseChecksum.Of(Content);
}

internal sealed record SyntaxFiles
{
	public const string Version = "9.9";
	public const string Xxmi = "<language name=\"Migoto\"/>";
	public const string Pcre2 = "<language name=\"PCRE2\"/>";
	public const string SublimeSyntax = "scope: source.migoto";
	public const string Snippet = "<snippet/>";

	public SyntaxFile VsCode { get; } = File("migoto-ini-0.13.1.vsix", "highlighting");

	public SyntaxFile Kate { get; init; } = new("kate.zip", Zip.Of(("kate-plugin/syntaxes/migoto.xml", Xxmi), ("kate-plugin/syntaxes/pcre2.xml", Pcre2)));

	public IReadOnlyList<SyntaxFile> KateEntries { get; } = [File("migoto.xml", Xxmi), File("pcre2.xml", Pcre2)];

	public SyntaxFile Sublime { get; init; } = new("Migoto.sublime-package", Zip.Of(
		("sublime-text-pkg/Migoto.sublime-syntax", SublimeSyntax),
		("sublime-text-pkg/Snippets/if.sublime-snippet", Snippet),
		("elsewhere/other.txt", "not part of the package")));

	public IReadOnlyList<SyntaxFile> SublimeEntries { get; } =
		[File("Migoto.sublime-syntax", SublimeSyntax), File("Snippets/if.sublime-snippet", Snippet)];

	public SyntaxFile NotepadLight { get; } = File("Migoto.udl.xml", "<UserLang name=\"Migoto\"/>");

	public SyntaxFile NotepadDark { get; } = File("Migoto (dark theme).udl.xml", "<UserLang name=\"Migoto (Dark)\"/>");

	public void Publish(FakeGitHub web)
	{
		foreach (var file in new[] { Kate, Sublime, NotepadLight, NotepadDark })
			web.Serve(file.Url, file.Content);

		web.Serve("https://github.com/lupomikti/migoto-vscode/releases/download/v0.13.1/" + VsCode.Name, VsCode.Content);
	}

	private static SyntaxFile File(string name, string text) => new(name, Encoding.UTF8.GetBytes(text));
}
