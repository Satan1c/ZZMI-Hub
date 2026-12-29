using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.Themes.Install;

namespace ZZMI_Hub.Gui.Themes.Layers;

internal sealed class ThemeLayers
{
	public Dictionary<string, ThemeValue> Values { get; } = Theme.Defaults();

	public List<string> Fonts { get; } = [];

	public Dictionary<string, ThemeAtlases.Atlas> Atlases { get; } = new(StringComparer.Ordinal);

	public List<Message> Problems { get; } = [];

	public List<ThemeOption> Add(ThemeManifest manifest, string? folder, string? scope, ThemeChoice choice)
	{
		var found = new List<Message>();
		CheckExtends(manifest, found);
		var options = Declared(manifest, found);
		AddOwn(manifest, folder, found);
		Report(found, scope);

		foreach (var option in options.Where(o => choice.Enabled(manifest.Id, o)))
			AddOption(manifest.Id, option, folder);

		return options;
	}

	private void AddOwn(ThemeManifest manifest, string? folder, List<Message> found)
	{
		foreach (var (name, atlas) in ThemeAtlases.Read(manifest, folder, found))
			Atlases[name] = atlas;

		Merge(ModuleReader.Read(manifest.Modules, folder, Atlases, found));
		Fonts.AddRange(FontFiles(manifest, folder, found));
	}

	private void AddOption(string owner, ThemeOption option, string? folder)
	{
		var found = new List<Message>();
		Merge(ModuleReader.Read(option.Modules, folder, Atlases, found));

		foreach (var problem in found)
			Problems.Add(Message.Of(MessageCode.ThemeOptionProblem, owner, option.Id).Because(problem));
	}

	private void Merge(Dictionary<string, ThemeValue> values)
	{
		foreach (var (key, value) in values)
			Values[key] = value;
	}

	private void Report(List<Message> found, string? scope)
	{
		foreach (var problem in found)
			Problems.Add(scope is null ? problem : Message.Of(MessageCode.ThemeLayerProblem, scope).Because(problem));
	}

	private static void CheckExtends(ThemeManifest manifest, List<Message> found)
	{
		if (manifest.IsOverlay && manifest.Extends is not null)
			found.Add(Message.Of(MessageCode.ThemeOverlayExtends));
	}

	private static List<ThemeOption> Declared(ThemeManifest manifest, List<Message> found)
	{
		var options = new List<ThemeOption>();
		foreach (var option in manifest.Options)
		{
			if (!InstalledThemes.IsValidId(option.Id))
				found.Add(Message.Of(MessageCode.ThemeIdInvalid, option.Id));
			else if (options.Any(o => o.Id == option.Id))
				found.Add(Message.Of(MessageCode.ThemeOptionRepeated, option.Id));
			else
				options.Add(option);
		}

		return options;
	}

	private static IEnumerable<string> FontFiles(ThemeManifest manifest, string? folder, List<Message> problems)
	{
		foreach (var file in manifest.Fonts)
		{
			if (ThemeFiles.Find(folder, file) is { } path)
				yield return path;
			else
				problems.Add(Message.Of(MessageCode.PathMissing, file));
		}
	}
}
