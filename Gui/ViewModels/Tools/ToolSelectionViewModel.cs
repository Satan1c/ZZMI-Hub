using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Tools;

public sealed partial class ToolSelectionViewModel : ObservableObject
{
	private readonly Dictionary<string, OptionViewModel> _editors = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, ToolOptionsViewModel> _sections = new(StringComparer.OrdinalIgnoreCase);
	private bool _applyingPreset;
	private readonly Dictionary<string, string> _stored = new(StringComparer.OrdinalIgnoreCase);

	public ToolSelectionViewModel(ApiCatalog catalog)
	{
		Tools = catalog.Tools.Select(t => new ToolViewModel(t)).ToList();
		SetPresets(catalog.Presets);

		foreach (var tool in Tools)
		{
			tool.PropertyChanged += (_, _) => ToolToggled();
			tool.Open = OpenOptions;
		}

		if (catalog.Presets.Count > 0)
			ApplyPreset(catalog.Presets[0]);
	}

	public IReadOnlyList<ToolViewModel> Tools { get; }

	public ObservableCollection<PresetViewModel> Presets { get; } = [];

	public Action<ApiPreset>? DeletePreset { get; set; }

	public void SetPresets(IEnumerable<ApiPreset> presets)
	{
		Presets.Clear();
		foreach (var preset in presets)
			Presets.Add(new PresetViewModel(preset, ApplyPreset, p => DeletePreset?.Invoke(p)));
	}

	public ObservableCollection<ResourceChoice> Resources { get; } = [];

	public ObservableCollection<OptionViewModel> Options { get; } = [];

	public ObservableCollection<ToolOptionsViewModel> Sections { get; } = [];

	public Func<ResourceChoice, BufferKind, Task<ApiLayoutSuggestion?>>? SuggestLayouts { get; set; }

	public event Action<ToolOptionsViewModel>? OptionsOpened;

	[ObservableProperty]
	public partial bool HasSelection { get; private set; }

	[ObservableProperty]
	public partial bool HasOptions { get; private set; }

	public IReadOnlyList<string> SelectedIds => Tools.Where(t => t.IsSelected).Select(t => t.Id).ToList();

	public bool IsReadOnly => Tools.Where(t => t.IsSelected).All(t => !t.Tool.ChangesFiles);

	public IReadOnlyDictionary<string, string?> Settings() =>
		Sections.SelectMany(s => s.Active).Where(o => o.IsSet).ToDictionary(o => o.Key, o => o.Value);

	public void SetResources(IEnumerable<ResourceChoice> resources)
	{
		var pickers = _editors.Values.OfType<ResourceOptionViewModel>().Select(p => (Picker: p, Chosen: p.Value ?? p.Wanted)).ToList();

		Resources.Clear();
		foreach (var resource in resources)
			Resources.Add(resource);

		foreach (var (picker, chosen) in pickers)
			picker.Reselect(chosen);
	}

	public void Restore(IReadOnlyList<string>? tools, IReadOnlyDictionary<string, string> options)
	{
		foreach (var (name, value) in options)
			_stored[name] = value;

		if (tools is not null)
		{
			_applyingPreset = true;
			foreach (var tool in Tools)
				tool.IsSelected = tools.Contains(tool.Id, StringComparer.OrdinalIgnoreCase);
			_applyingPreset = false;
		}

		foreach (var editor in _editors.Values)
		{
			if (_stored.GetValueOrDefault(editor.Key) is { } value)
				editor.Restore(value);
		}

		ShowEditors();
	}

	public (List<string> Tools, Dictionary<string, string> Options) Remembered()
	{
		foreach (var editor in _editors.Values)
		{
			if (editor.Stored is { } value)
				_stored[editor.Key] = value;
			else
				_stored.Remove(editor.Key);
		}

		return ([.. SelectedIds], new Dictionary<string, string>(_stored, StringComparer.OrdinalIgnoreCase));
	}

	public void ApplyPreset(ApiPreset preset)
	{
		_applyingPreset = true;
		foreach (var tool in Tools)
			tool.IsSelected = preset.Tools.Contains(tool.Id, StringComparer.OrdinalIgnoreCase);
		_applyingPreset = false;

		foreach (var editor in Editors())
			editor.Reset(preset.Defaults.GetValueOrDefault(editor.Key) ?? preset.Defaults.GetValueOrDefault(editor.Name));

		ShowEditors();
	}

	private void ToolToggled()
	{
		if (!_applyingPreset)
			ShowEditors();
	}

	private void ShowEditors()
	{
		Options.Clear();
		foreach (var editor in Editors())
			Options.Add(editor);

		ShowSections();
		HasSelection = Tools.Any(t => t.IsSelected);
		HasOptions = Options.Count > 0;
	}

	private void ShowSections()
	{
		Sections.Clear();
		foreach (var tool in Tools.Where(t => t.IsSelected && t.HasOptions))
			Sections.Add(Section(tool));
	}

	private ToolOptionsViewModel Section(ToolViewModel tool) =>
		_sections.TryGetValue(tool.Id, out var section)
			? section
			: _sections[tool.Id] = new ToolOptionsViewModel(tool, [.. tool.Tool.Options.Select(o => Editor(tool, o))], Suggest);

	private Task<ApiLayoutSuggestion?> Suggest(ResourceChoice choice, BufferKind kind) =>
		SuggestLayouts?.Invoke(choice, kind) ?? Task.FromResult<ApiLayoutSuggestion?>(null);

	private void OpenOptions(ToolViewModel tool)
	{
		tool.IsSelected = true;
		var section = Section(tool);
		section.IsExpanded = true;
		OptionsOpened?.Invoke(section);
	}

	private IEnumerable<OptionViewModel> Editors() =>
		Tools.Where(t => t.IsSelected).SelectMany(t => t.Tool.Options.Select(o => Editor(t, o)));

	private OptionViewModel Editor(ToolViewModel tool, ApiOption option)
	{
		var key = $"{tool.Id}.{option.Name}";
		if (_editors.TryGetValue(key, out var editor))
			return editor;

		editor = OptionViewModel.For(tool.Id, option, Resources);
		if (_stored.GetValueOrDefault(editor.Key) is { } value)
			editor.Restore(value);

		return _editors[key] = editor;
	}
}
