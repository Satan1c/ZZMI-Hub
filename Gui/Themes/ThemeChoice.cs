using ZZMI_Hub.Gui.Themes.Format;

namespace ZZMI_Hub.Gui.Themes;

public sealed record ThemeChoice(IReadOnlyList<string> Overlays, IReadOnlyDictionary<string, List<string>> Options)
{
	public static readonly ThemeChoice None = new([], new Dictionary<string, List<string>>());

	public bool Enabled(string owner, ThemeOption option) =>
		Options.TryGetValue(owner, out var on) ? on.Contains(option.Id) : option.Default;
}
