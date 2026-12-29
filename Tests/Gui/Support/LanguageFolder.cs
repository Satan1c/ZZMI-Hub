using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.ViewModels.Localization;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class LanguageFolder : IDisposable
{
	private readonly TempFolder _folder = new();

	public string Path => _folder.Path;

	public List<string> Revealed { get; } = [];

	public static string Manifest(string members = "") => $$"""{ "name": "Test", "author": "Ann", "version": "1.2.0"{{members}} }""";

	public LanguageFolder Add(string id, string messages, string? manifest = null) =>
		Write(id, LanguageManifest.FileName, manifest ?? Manifest()).Write(id, LanguageReader.MessagesFile, "key,text\n" + messages);

	public LanguageFolder Write(string id, string name, string text)
	{
		var folder = Directory.CreateDirectory(System.IO.Path.Combine(Path, id)).FullName;
		File.WriteAllText(System.IO.Path.Combine(folder, name), text);

		return this;
	}

	public void Remove(string id) => Directory.Delete(System.IO.Path.Combine(Path, id), recursive: true);

	public LanguageViewModel Open(string? language = null) => new(new HubSettings { Language = language }, Revealed.Add, Path);

	public void Dispose()
	{
		Language.Current = Language.English;
		_folder.Dispose();
	}
}
