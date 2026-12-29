using System.Globalization;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.Themes.Layers;
using ZZMI_Hub.Gui.Themes.Tokens;

namespace ZZMI_Hub.Gui.Themes;

public readonly record struct ThemeValue(string Text, string? Folder);

public sealed class Theme
{
	internal Theme(ThemeManifest manifest, string? folder, IReadOnlyDictionary<string, ThemeValue> values)
	{
		(Manifest, Folder, _values) = (manifest, folder, values);
	}

	private readonly IReadOnlyDictionary<string, ThemeValue> _values;

	public ThemeManifest Manifest { get; }

	public string Id => Manifest.Id;

	public string Name => Manifest.Name;

	public string? Folder { get; }

	public Message? Unsupported { get; internal init; }

	public bool IsSupported => Unsupported is null;

	public bool IsOverlay => Manifest.IsOverlay;

	public IReadOnlyList<ThemeOption> Options { get; internal init; } = [];

	public IReadOnlyList<OptionGroup> ParentOptions { get; internal init; } = [];

	public IReadOnlyList<OptionGroup> OptionGroups => [new OptionGroup(Id, Name, Options), .. ParentOptions];

	public PackSource Source => PackSource.Of(Id, Manifest.Git);

	public IReadOnlyList<Message> Problems { get; internal init; } = [];

	public IReadOnlyList<string> FontFiles { get; internal init; } = [];

	internal IReadOnlyDictionary<string, ThemeAtlases.Atlas> Atlases { get; init; } = new Dictionary<string, ThemeAtlases.Atlas>();

	public static readonly Theme Plain = new(
		new ThemeManifest { Format = ThemeManifest.CurrentFormat, Id = ThemeManifest.PlainId, Name = "Plain", Author = "ZZMI-Hub" },
		null,
		Defaults());

	internal static Dictionary<string, ThemeValue> Defaults() =>
		ThemeTokens.All.ToDictionary(t => t.Key, t => new ThemeValue(t.Default, null), StringComparer.Ordinal);

	public ThemeValue this[string key] => _values[key];

	public string Text(string key) => this[key].Text;

	public string? Optional(string key) => this[key].Text is { Length: > 0 } text ? text : null;

	public double Number(string key) => double.Parse(Text(key), CultureInfo.InvariantCulture);

	public double? OptionalNumber(string key) => Optional(key) is { } text ? double.Parse(text, CultureInfo.InvariantCulture) : null;

	public bool Switch(string key) => Text(key) == "true";

	public bool? OptionalSwitch(string key) => Optional(key) is { } text ? text == "true" : null;

	public ThemeTexture? Texture(string key)
	{
		var (text, folder) = this[key];
		if (text == ThemeAtlases.None)
			return null;

		return ThemeAtlases.Find(Atlases, text) ?? (ThemeFiles.Find(folder, text) is { } path ? new ThemeTexture(path, null) : null);
	}
}
