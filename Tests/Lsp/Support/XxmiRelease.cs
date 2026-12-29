using System.Text;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Lsp.Support;

internal static class XxmiRelease
{
	public const string Version = "1.0.1";
	public const string Newer = "1.1.0";
	private static readonly SyntaxFile OtherSyntax = new("other.xml", Encoding.UTF8.GetBytes("<language name=\"Other\"/>"));

	private static readonly string Manifest = $$"""
		{
		  "manifestVersion": 1,
		  "roots": {
		    "neovim": { "linux": "~/.config/nvim", "macos": "~/.config/nvim", "windows": "%LOCALAPPDATA%/nvim" },
		    "kate-config": {
		      "linux": "~/.config/kate", "linux-flatpak": "~/.var/app/org.kde.kate/config/kate",
		      "macos": "~/Library/Application Support/kate", "windows": "%LOCALAPPDATA%/kate"
		    },
		    "kate-syntax": { "linux": "~/.local/share/org.kde.syntax-highlighting/syntax" }
		  },
		  "files": [
		    { "editor": "neovim", "root": "neovim", "source": "editors/neovim/lsp/xxmi.lua", "target": "lsp/xxmi.lua" },
		    { "editor": "kate", "root": "kate-config", "source": "editors/kate/settings.json", "target": "lspclient/settings.json", "mode": "merge-json" },
		    { "editor": "kate", "root": "kate-syntax", "url": "{{OtherSyntax.Url}}", "sha256": "{{OtherSyntax.Sha256}}", "target": "migoto.xml" }
		  ]
		}
		""";

	private const string KateSettings =
		"""{ "servers": { "migoto": { "command": ["xxmi-lsp", "--stdio"], "highlightingModeRegex": "^Migoto$" } } }""";

	public static (string Name, string Text)[] Files(Platform platform, string version = Version) =>
	[
		(platform.CliName, "xxmi " + version),
		(platform.ServerName, "xxmi-lsp " + version),
		("LICENSE", "licence"),
		("README.txt", "readme"),
		("editors/manifest.json", Manifest),
		("editors/neovim/lsp/xxmi.lua", "return {}"),
		("editors/kate/settings.json", KateSettings),
	];

	public static void Publish(FakeGitHub github, Platform platform, string version, params (string Name, string Text)[] files)
	{
		github.Publish(
			Installer.Repository, version,
			(platform.ZipName(version), Zip.Of(files)), (Platform.VsixName(version), Encoding.UTF8.GetBytes("extension " + version)));
		github.Serve(OtherSyntax.Url, OtherSyntax.Content);
	}
}
