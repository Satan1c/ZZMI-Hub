using System.Text.Json;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.Themes.Layers;

namespace ZZMI_Hub.Gui.Themes.Install;

public sealed class ThemeUpdates(PackUpdater updater)
{
	public static string NameOf(Theme theme) => $"the {theme.Name} theme";

	public static IEnumerable<Theme> Updatable(string themesFolder) =>
		InstalledThemes.List(themesFolder).Themes.Where(theme => theme.Source.Url is not null);

	public PackUpdate Check(Theme theme, CancellationToken cancel = default) =>
		updater.Check(NameOf(theme), theme.Source.Url, theme.Folder!, cancel);

	public PackUpdate Apply(Theme theme, string themesFolder, CancellationToken cancel = default) =>
		updater.Apply(
			NameOf(theme), theme.Source.Url, theme.Folder!, fresh => Validate(theme, themesFolder, fresh), cancel);

	private static void Validate(Theme installed, string themesFolder, string fresh)
	{
		var manifest = Read(fresh, installed.Id);
		if (manifest.Id != installed.Id)
			throw new MessageException(MessageCode.IdMismatch, installed.Id, manifest.Id);

		var known = InstalledThemes.List(themesFolder).Themes
			.ToDictionary(t => t.Id, t => new InstalledPack(t.Manifest, t.Folder!));
		known[manifest.Id] = new InstalledPack(manifest, fresh);

		if (manifest.Resolve(fresh, known).Unsupported is { } reason)
			throw Unusable(installed.Id, reason);
	}

	private static ThemeManifest Read(string folder, string id)
	{
		try
		{
			return InstalledThemes.ParseManifest(File.ReadAllText(Path.Combine(folder, ThemeManifest.FileName)));
		}
		catch (JsonException exception)
		{
			throw Unusable(id, ThemeProblems.Unread(ThemeManifest.FileName, exception));
		}
	}

	private static MessageException Unusable(string id, Message reason) =>
		new(Message.Of(MessageCode.Unusable, id).Because(reason));
}
