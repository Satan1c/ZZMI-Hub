using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Safety.Packs;

internal sealed class InstalledPack : IDisposable
{
	public const string Id = "uk";

	private readonly TempFolder _packs = new();
	private readonly LanguageUpdates _updates = new(new PackUpdater());
	private readonly InstalledLanguage _language;

	public InstalledPack(string? git = null)
	{
		Write("manifest.json", ManifestOf("Old", git ?? Source.Url));
		_language = Languages.List(Folder).Languages.Single();
	}

	public LocalRepository Source { get; } = new();

	public string Folder => _packs.Path;

	public string Name => Languages.Load(Folder, Id).Name;

	public IEnumerable<string?> Folders => Directory.GetDirectories(Folder).Select(Path.GetFileName);

	public static string ManifestOf(string name, string? git = null) => $$"""{ "name": "{{name}}", "git": "{{git}}" }""";

	public string PathOf(string file) => Path.Combine(Folder, Id, file);

	public void Write(string file, string text)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(PathOf(file))!);
		File.WriteAllText(PathOf(file), text);
	}

	public void Publish(string name) => Source.Write("manifest.json", ManifestOf(name)).Commit(DateTimeOffset.UnixEpoch);

	public PackUpdate Check() => _updates.Check(_language, Imported(), TestContext.Current.CancellationToken);

	public PackUpdate Update(CancellationToken? cancel = null) =>
		_updates.Apply(_language, Imported(), cancel ?? TestContext.Current.CancellationToken);

	public void Dispose()
	{
		Source.Dispose();
		_packs.Dispose();
	}

	private string Imported()
	{
		Source.Import();

		return Folder;
	}
}
