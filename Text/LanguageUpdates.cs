using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;

namespace ZZMI_Hub.Text;

public sealed class LanguageUpdates(PackUpdater updater)
{
	public static string NameOf(InstalledLanguage language) =>
		language.Manifest.Name.Length > 0 ? language.Manifest.Name : language.Id;

	public static IEnumerable<InstalledLanguage> Updatable(string languagesFolder) =>
		Languages.List(languagesFolder).Languages.Where(language => language.Source.Url is not null);

	public PackUpdate Check(InstalledLanguage language, string languagesFolder, CancellationToken cancel = default) =>
		updater.Check(NameOf(language), language.Source.Url, Path.Combine(languagesFolder, language.Id), cancel);

	public PackUpdate Apply(InstalledLanguage language, string languagesFolder, CancellationToken cancel = default) =>
		updater.Apply(
			NameOf(language), language.Source.Url, Path.Combine(languagesFolder, language.Id),
			fresh => Validate(language, fresh), cancel);

	private static void Validate(InstalledLanguage installed, string fresh)
	{
		var language = Languages.Load(Path.GetDirectoryName(fresh)!, Path.GetFileName(fresh));
		if (language.Warning is { Code: MessageCode.NotValid } failed)
			throw new MessageException(Message.Of(MessageCode.Unusable, installed.Id).Because(failed));
	}
}
