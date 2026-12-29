using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Gui.ViewModels.Appearance;

internal sealed record ThemeListing(List<Theme> Themes, List<Message> Problems)
{
	public static ThemeListing Of((List<Theme> Themes, List<Message> Problems) found) =>
		new(found.Themes, found.Problems);

	public List<ThemeStamp> Stamps() =>
	[
		.. Themes.Select(t => new ThemeStamp(
			t.Id, t.Manifest.Version, t.Unsupported?.Sentence(), t.Source.Problem?.Sentence())),
		.. Problems.Select(m => new ThemeStamp("", "", null, m.Sentence())),
	];
}
