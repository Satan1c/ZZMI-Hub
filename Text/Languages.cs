using System.Text;
using System.Text.Json;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;

namespace ZZMI_Hub.Text;

public readonly record struct InstalledLanguage(string Id, LanguageManifest Manifest)
{
	public PackSource Source => PackSource.Of(Id, Manifest.Git);
}

public static class Languages
{
	public static (List<InstalledLanguage> Languages, List<Message> Problems) List(string folder)
	{
		var languages = new List<InstalledLanguage>();
		var problems = new List<Message>();

		foreach (var directory in PackFolders.List(folder, problems))
		{
			var id = Path.GetFileName(directory);
			if (id == Language.EnglishId || PackFolders.IsLeftover(id))
				continue;

			try
			{
				var language = new InstalledLanguage(id, Manifest(directory));
				languages.Add(language);
				if (language.Source.Problem is { } problem)
					problems.Add(problem);
			}
			catch (MessageException exception)
			{
				problems.Add(exception.Payload);
			}
		}

		return (languages, problems);
	}

	public static Language Load(string folder, string? id)
	{
		if (id is null or Language.EnglishId)
			return Language.English;

		var directory = Path.Combine(folder, id);
		try
		{
			var manifest = Manifest(directory);
			var messages = Path.Combine(directory, LanguageReader.MessagesFile);
			var (templates, problems) = File.Exists(messages)
				? LanguageReader.Read(Path.Combine(id, LanguageReader.MessagesFile), File.ReadAllText(messages))
				: ([], []);

			return new Language(id, manifest.Name, templates, problems, manifest.App);
		}
		catch (MessageException exception)
		{
			return EnglishFor(exception.Payload);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return EnglishFor(Message.Of(MessageCode.NotValid, id).Because(Message.From(exception)));
		}
	}

	private static Language EnglishFor(Message problem) =>
		new(Language.EnglishId, Language.English.Name, new Dictionary<MessageCode, string>(), [problem]);

	public static bool WriteReference(string folder, string version)
	{
		var directory = Path.Combine(folder, Language.EnglishId);
		var manifest = Path.Combine(directory, LanguageManifest.FileName);
		if (File.Exists(manifest) && AppOf(manifest) == version)
			return false;

		Directory.CreateDirectory(directory);
		File.WriteAllText(manifest, ReferenceManifest(version));
		// Spreadsheets need the byte order mark to open the file as UTF-8.
		File.WriteAllText(Path.Combine(directory, LanguageReader.MessagesFile), LanguageReader.BuiltInText(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
		return true;
	}

	private static LanguageManifest Manifest(string directory)
	{
		var path = Path.Combine(directory, LanguageManifest.FileName);
		var notALanguage = Message.Of(MessageCode.NotValid, Path.GetFileName(directory));
		if (!File.Exists(path))
			throw new MessageException(notALanguage.Because(Message.Of(MessageCode.PathMissing, path)));

		try
		{
			if (PackLinks.Find(directory) is { } link)
				throw new MessageException(notALanguage.Because(Message.Of(MessageCode.PackHasLink, link)));

			return Read(path) ?? throw new JsonException("empty");
		}
		catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
		{
			throw new MessageException(notALanguage.Because(Message.From(exception)));
		}
	}

	private static string? AppOf(string manifest)
	{
		try
		{
			return Read(manifest)?.App;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private static LanguageManifest? Read(string path) => JsonSerializer.Deserialize(File.ReadAllText(path), LanguageJson.Default.LanguageManifest);

	private static string ReferenceManifest(string version) => $$"""
		// English as ZZMI-Hub ships it. Copy this folder under a new name, such as "uk", to make a language:
		// change the name, then translate the lines of messages.csv you want; lines left out or empty stay English.
		// ZZMI-Hub rewrites this folder when it updates and never reads it: English is built in.
		{
			"name": "English",
			"version": "{{version}}",
			"author": "ZZMI-Hub",

			// The ZZMI-Hub version the texts were written for. A language made for another version still loads;
			// texts that no longer fit show in English, and the app says which.
			"app": "{{version}}"
		}

		""";
}
