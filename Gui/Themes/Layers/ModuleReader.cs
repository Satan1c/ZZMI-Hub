using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.Themes.Tokens;

namespace ZZMI_Hub.Gui.Themes.Layers;

internal static partial class ModuleReader
{
	[GeneratedRegex("^#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")]
	private static partial Regex ColorRegex();

	public static Dictionary<string, ThemeValue> Read(
		IReadOnlyDictionary<string, string> modules, string? folder,
		IReadOnlyDictionary<string, ThemeAtlases.Atlas> atlases, List<Message> problems)
	{
		var values = new Dictionary<string, ThemeValue>(StringComparer.Ordinal);
		foreach (var (module, file) in modules)
		{
			if (!ThemeModules.All.Contains(module))
				problems.Add(Message.Of(MessageCode.NotValid, module).Because(Message.Of(MessageCode.ThemeModuleUnknown)));
			else if (ThemeFiles.Find(folder, file) is not { } path)
				problems.Add(Message.Of(MessageCode.PathMissing, file));
			else
				ReadModule(module, path, folder, atlases, values, problems);
		}

		return values;
	}

	private static void ReadModule(
		string module, string path, string? folder, IReadOnlyDictionary<string, ThemeAtlases.Atlas> atlases,
		Dictionary<string, ThemeValue> values, List<Message> problems)
	{
		Dictionary<string, JsonElement> entries;
		try
		{
			entries = JsonSerializer.Deserialize(File.ReadAllText(path), ThemeJson.Default.DictionaryStringJsonElement) ?? [];
		}
		catch (Exception exception) when (ThemeProblems.IsReadFailure(exception))
		{
			problems.Add(ThemeProblems.Unread(Path.GetFileName(path), exception));
			return;
		}

		foreach (var (name, element) in entries)
		{
			if (ThemeTokens.Find($"{module}.{name}") is not { } token)
				problems.Add(Message.Of(MessageCode.ThemeValueUnknown, module, name));
			else if (Parse(token, element, folder, atlases) is { } text)
				values[token.Key] = new ThemeValue(text, folder);
			else
				problems.Add(Message.Of(MessageCode.ThemeValueInvalid, module, name, element.GetRawText()));
		}
	}

	public static string? Parse(ThemeToken token, JsonElement element, string? folder, IReadOnlyDictionary<string, ThemeAtlases.Atlas> atlases)
	{
		if (token.Optional && (element.ValueKind == JsonValueKind.Null || element is { ValueKind: JsonValueKind.String } && element.GetString() == ""))
			return "";

		return token.Kind switch
		{
			TokenKind.Number when element.ValueKind == JsonValueKind.Number =>
				Math.Clamp(element.GetDouble(), token.Min, token.Max).ToString(CultureInfo.InvariantCulture),
			TokenKind.Switch when element.ValueKind is JsonValueKind.True or JsonValueKind.False => element.GetBoolean() ? "true" : "false",
			_ when element.ValueKind != JsonValueKind.String => null,
			_ => Text(token, element.GetString()!, folder, atlases),
		};
	}

	private static string? Text(ThemeToken token, string text, string? folder, IReadOnlyDictionary<string, ThemeAtlases.Atlas> atlases) => token.Kind switch
	{
		TokenKind.Color => ColorRegex().IsMatch(text) ? text : null,
		TokenKind.Choice => token.Choices.Contains(text) ? text : null,
		TokenKind.Texture => text == ThemeAtlases.None || ThemeAtlases.Find(atlases, text) is not null || ThemeFiles.Find(folder, text) is not null ? text : null,
		TokenKind.Font => text,
		_ => null,
	};
}
