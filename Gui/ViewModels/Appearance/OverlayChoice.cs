using System.Collections.ObjectModel;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.Themes.Format;

namespace ZZMI_Hub.Gui.ViewModels.Appearance;

internal sealed class OverlayChoice
{
	private readonly List<string> _overlays;
	private readonly Dictionary<string, List<string>> _options;
	private HashSet<string> _usable = [];

	public OverlayChoice(HubSettings settings)
	{
		_overlays = [.. (settings.ThemeOverlays ?? []).Distinct()];
		_options = (settings.ThemeOptions ?? []).ToDictionary(p => p.Key, p => (p.Value ?? []).ToList());
	}

	public ThemeChoice Current => new([.. _overlays.Where(_usable.Contains)], _options);

	public void Offer(IEnumerable<Theme> overlays) => _usable = [.. overlays.Where(o => o.IsSupported).Select(o => o.Id)];

	public bool IsTicked(string id) => _usable.Contains(id) && _overlays.Contains(id);

	public bool IsOn(OptionGroup group, ThemeOption option) => Current.Enabled(group.OwnerId, option);

	public void Tick(string id, bool on)
	{
		if (on)
			_overlays.Add(id);
		else
			_overlays.Remove(id);
	}

	public bool Move(string id, int step)
	{
		var ticked = _overlays.Where(IsTicked).ToList();
		var from = ticked.IndexOf(id);
		var to = from + step;
		if (from < 0 || to < 0 || to >= ticked.Count)
			return false;

		var (first, second) = (_overlays.IndexOf(id), _overlays.IndexOf(ticked[to]));
		(_overlays[first], _overlays[second]) = (_overlays[second], _overlays[first]);
		return true;
	}

	public void Switched(OptionGroup group, ThemeOption option, bool on)
	{
		var choice = Current;
		var kept = group.Options.Where(o => o.Id == option.Id ? on : choice.Enabled(group.OwnerId, o));
		_options[group.OwnerId] = [.. kept.Select(o => o.Id)];
	}

	public void Arrange(ObservableCollection<OverlayViewModel> rows)
	{
		var wanted = rows.OrderBy(o => IsTicked(o.Id) ? _overlays.IndexOf(o.Id) : int.MaxValue).ToList();
		for (var i = 0; i < wanted.Count; i++)
		{
			if (rows.IndexOf(wanted[i]) is var from && from != i)
				rows.Move(from, i);
		}
	}

	public void Remember(HubSettings settings)
	{
		settings.ThemeOverlays = [.. _overlays];
		settings.ThemeOptions = _options.ToDictionary(p => p.Key, p => p.Value.ToList());
	}
}
