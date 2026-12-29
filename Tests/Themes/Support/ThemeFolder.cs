using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.Themes.Install;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Themes.Support;

internal sealed class ThemeFolder : IDisposable
{
	private readonly TempFolder _folder = new();

	public ThemeFolder(string? root = null) => Root = Directory.CreateDirectory(root ?? Path.Combine(_folder.Path, "themes")).FullName;

	public static readonly string Shipped = Path.GetFullPath(Path.Combine(ModCases.Folder, "..", "..", "Themes"));

	public string Root { get; }

	public string Outside => _folder.Path;

	public List<Theme> Themes => InstalledThemes.List(Root).Themes;

	public List<Message> Problems => InstalledThemes.List(Root).Problems;

	public Theme this[string id] => Themes.Single(theme => theme.Id == id);

	public string PathOf(params string[] parts) => Path.Combine([Root, .. parts]);

	public ThemeFolder Add(string id, params (string Name, string Text)[] files) => Add(id, "", files);

	public ThemeFolder Add(string id, string members, params (string Name, string Text)[] files) =>
		Write(id, [ThemeText.Manifest(id, members, files), .. files]);

	public ThemeFolder Write(string folder, params (string Name, string Text)[] files)
	{
		Directory.CreateDirectory(PathOf(folder));

		foreach (var (name, text) in files)
		{
			var path = PathOf(folder, name);
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(path, text);
		}

		return this;
	}

	public Theme Compose(string id, string[] overlays, params (string Owner, string[] Options)[] options)
	{
		var chosen = options.ToDictionary(o => o.Owner, o => o.Options.ToList());

		return InstalledThemes.Compose(this[id], Themes, new ThemeChoice(overlays, chosen));
	}

	public void Dispose() => _folder.Dispose();
}
