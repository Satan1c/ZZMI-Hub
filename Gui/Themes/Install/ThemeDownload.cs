using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Gui.Themes.Install;

public sealed record ThemeInstall(Theme? Theme, bool UpToDate, Message? Failure = null)
{
	public Message FailureOrDefault(string asset) => Failure ?? Message.Of(MessageCode.CouldNotDownload, asset);
}

public sealed class ThemeDownload(HttpClient client, Func<string?>? token = null)
{
	public const string StreetAsset = "ZZMI-Hub-Theme-Street.zip";

	public async Task<ThemeInstall> Install(
		string repository, string version, string asset, string themesFolder, string themeId,
		CancellationToken cancel = default)
	{
		if (GitManaged(themesFolder, themeId) is { } managed)
			return new ThemeInstall(managed, true);

		ThemeInstall? current = null;
		var fetch = await new CheckedRelease(client, token).Fetch(
			repository, version, asset,
			checksum => (current = Current(themesFolder, checksum)) is not null,
			bytes => Unpack(bytes, asset, themesFolder), cancel);

		return fetch.Outcome switch
		{
			ReleaseOutcome.Downloaded => new ThemeInstall(fetch.Value, false),
			ReleaseOutcome.UpToDate => current!,
			_ => new ThemeInstall(null, false, fetch.CouldNotDownload(asset)),
		};
	}

	private static Theme? GitManaged(string themesFolder, string themeId) =>
		InstalledThemes.List(themesFolder).Themes.FirstOrDefault(theme =>
			theme.Id == themeId && theme.Source.Url is not null
			&& File.Exists(Path.Combine(theme.Folder!, PackUpdater.RecordFile)));

	private static ThemeInstall? Current(string themesFolder, string checksum) =>
		ThemeChecksums.Find(themesFolder, checksum) is { } theme ? new ThemeInstall(theme, true) : null;

	private static Theme Unpack(byte[] package, string asset, string themesFolder)
	{
		using var zip = new MemoryStream(package);
		var theme = ThemePackage.Install(zip, asset, themesFolder);
		ThemeChecksums.Record(theme, ReleaseChecksum.Of(package));

		return theme;
	}
}
