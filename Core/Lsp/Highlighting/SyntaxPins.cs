namespace ZZMI_Hub.Core.Lsp.Highlighting;

internal readonly record struct PinnedEntry(string Name, string Sha256);

internal sealed record SyntaxPins(
	string Version, PinnedFile Kate, IReadOnlyList<PinnedEntry> KateEntries, PinnedFile Sublime, IReadOnlyList<PinnedEntry> SublimeEntries,
	PinnedFile NotepadLight, PinnedFile NotepadDark)
{
	private const string Release = "2026.10.21+32e1c86";
	private const string Commit = "32e1c86463ea51958e9acf4d2c8469440cdb11ed";
	private const string ReleaseFolder = "https://github.com/lupomikti/3dmigoto-ini-extensions/releases/download/2026.10.21%2B32e1c86/";
	private const string NotepadFolder = "https://raw.githubusercontent.com/lupomikti/3dmigoto-ini-extensions/" + Commit + "/npp-plugin/";

	public static readonly SyntaxPins Default = new(
		Release,
		new PinnedFile("migoto-" + Release + ".kate.zip", ReleaseFolder + "migoto-2026.10.21%2B32e1c86.kate.zip",
			"21b103e842bd7ee98983b685135f043e0d8bc6bc02e004ca8b5cad92128791bc"),
		[
			new PinnedEntry("migoto.xml", "a556be8590ba2fcf6a82ab3f8e1b5aae77de0987368d67358c86cbb8b25c34c4"),
			new PinnedEntry("pcre2.xml", "626fe87cbacd5f74e551b5798fa58c12c840ad54d76534152aeefacfd6156b83"),
		],
		new PinnedFile("Migoto-" + Release + ".sublime-package", ReleaseFolder + "Migoto-2026.10.21%2B32e1c86.sublime-package",
			"f00edbfa1a05cec43d51696e29861038bb0d4646753877660de61860e7366c47"),
		[
			new PinnedEntry("Add Double Semi Comment.sublime-macro", "77c79351ce62fb5347fa5787a8cf5e6dd1c6efd0fe2c5229b3c61956465f2228"),
			new PinnedEntry("Add Double Semi In Comment Fold.sublime-macro", "aae2b3b5311497df12d6a2dd0a408f90ac69328a5845270396b0c54e9eff0e13"),
			new PinnedEntry("Comments.tmPreferences", "ecc9e5d477046eaf8e6e30e3527611825a2eab8ac52b36507cd239039a271d4d"),
			new PinnedEntry("Default.sublime-keymap", "80cd8b664f147e1e4427d581ac0aa3348951a985260350786c7941882d1bec55"),
			new PinnedEntry("Fold.tmPreferences", "4c590518c5943cb4a85b3dd2a684dcc8218726e1a7e514ba28c39fa55b671781"),
			new PinnedEntry("Indentation Rules.tmPreferences", "708884f0dc7f14091a15df692672393c00e02451ddf3ae16264df79f9188d1a2"),
			new PinnedEntry("LICENSE.md", "230184f60bae2feaf244f10a8bac053c8ff33a183bcc365b4d8b876d2b7f4809"),
			new PinnedEntry("Migoto.sublime-settings", "cd1fddefc5d9781a19e6013fdaadc29deafd91d94096b75f3c76757f44b43253"),
			new PinnedEntry("Migoto.sublime-syntax", "bdc75bb19b3920380328aa1dafd552ac426962100879a0c9c7b604d2f072a731"),
			new PinnedEntry("PCRE2-Replace.sublime-syntax", "9a5f759974977235680e7f467e94c459621ac40f31adefef9ccf79edb4ac7100"),
			new PinnedEntry("PCRE2.sublime-syntax", "a4b037f95ebc351f693a7e425b48c97f6c6e20736916038de8b9ff73fc137699"),
			new PinnedEntry("README.md", "3dd8badb6518b695fffe9de50f50d83d3f0ac7943a2055e2159531dc640aaf4f"),
			new PinnedEntry("Snippets/if-elif-else.sublime-snippet", "47232cdb33ef7b01394ff7fbed9da146bf6e859e93f264ee0499f021c3d75e21"),
			new PinnedEntry("Snippets/if-else.sublime-snippet", "8aef900a2cb62d6ff0d15e5707396568b88ed340cd74da3b3ef741e15109247e"),
			new PinnedEntry("Snippets/if.sublime-snippet", "76d5d3cdd9672faeaf540c94d792728c595957ae143f4ec4f328b059c06cd493"),
			new PinnedEntry("Symbol List.tmPreferences", "608095c8902c7af7b6772f2e88ad135b73a6ca87cc5e43f8ea23a61896a8a978"),
		],
		new PinnedFile("Migoto.udl.xml", NotepadFolder + "Migoto.udl.xml",
			"d895f43456924d6e4ba7eaa08abcabe23e4f0a16e8f1cec7ac115afe5a09dde1"),
		new PinnedFile("Migoto (dark theme).udl.xml", NotepadFolder + "Migoto%20%28dark%20theme%29.udl.xml",
			"5a5fc2c7d1f698a0124e8f51a6d2c65ca736961b8c1be1628df395728958f397"));
}
