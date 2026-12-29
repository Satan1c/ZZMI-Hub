using System.Text.Json;
using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Tools;

namespace ZZMI_Hub.Host.Presets;

public static partial class UserPresets
{
	[GeneratedRegex("^(?!(?:con|prn|aux|nul|com[0-9]|lpt[0-9])$)[a-z0-9][a-z0-9_-]*$")]
	private static partial Regex IdRegex();

	public static (List<ToolPreset> Presets, List<Message> Problems) Read(string folder)
	{
		var presets = new List<ToolPreset>();
		var problems = new List<Message>();
		if (!Directory.Exists(folder))
			return (presets, problems);

		foreach (var file in FilesIn(folder, problems))
		{
			try
			{
				if (Parse(file) is { } preset)
					presets.Add(preset.ToPreset());
				else
					problems.Add(Message.Of(MessageCode.NotValid, Path.GetFileName(file)));
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
				problems.Add(Unreadable(Path.GetFileName(file), exception));
			}
		}

		return (presets, problems);
	}

	public static void Save(string folder, ToolPreset preset)
	{
		if (!IdRegex().IsMatch(preset.Id))
			throw new MessageException(MessageCode.PresetIdInvalid, preset.Id);

		var others = Read(folder).Presets.Where(p => !p.Id.Equals(preset.Id, StringComparison.OrdinalIgnoreCase));
		var catalog = ToolCatalog.Load(others);
		ToolCatalog.Add(catalog.Registry, preset);

		Directory.CreateDirectory(folder);
		File.WriteAllText(PathOf(folder, preset.Id), JsonSerializer.Serialize(PresetFile.From(preset), PresetJson.Default.PresetFile));
	}

	public static bool Delete(string folder, string id)
	{
		var path = PathOf(folder, id);
		if (!IdRegex().IsMatch(id) || !File.Exists(path))
			return false;

		File.Delete(path);
		return true;
	}

	private static IEnumerable<string> FilesIn(string folder, List<Message> problems)
	{
		try
		{
			return Directory.GetFiles(folder, "*.json").Order(StringComparer.Ordinal);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			problems.Add(Unreadable(folder, exception));
			return [];
		}
	}

	private static Message Unreadable(string name, Exception exception) =>
		Message.Of(MessageCode.CouldNotRead, name).Because(Message.From(exception));

	private static string PathOf(string folder, string id) => Path.Combine(folder, id + ".json");

	private static PresetFile? Parse(string file)
	{
		try
		{
			return JsonSerializer.Deserialize(File.ReadAllText(file), PresetJson.Default.PresetFile) is { Id.Length: > 0 } preset ? preset : null;
		}
		catch (JsonException)
		{
			return null;
		}
	}
}
