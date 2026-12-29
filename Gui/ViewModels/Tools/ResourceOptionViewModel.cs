using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Tools;

public sealed record ResourceChoice(string Name, int? Stride, string Mod = "", BufferKind Kind = BufferKind.Any, string IniPath = "")
{
	public string Display => ResourceNames.Display(Name);

	public string Label => Stride is { } stride ? $"{Display} (stride {stride})" : Display;
}

public sealed partial class BufferGroupViewModel(string mod, IReadOnlyList<ResourceChoice> buffers, bool open) : ObservableObject
{
	public string Mod { get; } = mod;

	public IReadOnlyList<ResourceChoice> Buffers { get; } = buffers;

	[ObservableProperty]
	public partial bool IsExpanded { get; set; } = open;
}

public sealed partial class BufferFilterViewModel(BufferKind kind, ResourceOptionViewModel owner) : ObservableObject
{
	public BufferKind Kind { get; } = kind;

	public string Label => Kind == BufferKind.Any ? "All" : Kind.ToString();

	public bool IsOn
	{
		get => owner.Filter == Kind;
		set
		{
			if (value)
				owner.Filter = Kind;
		}
	}

	internal void Changed() => OnPropertyChanged(nameof(IsOn));
}

public sealed partial class ResourceOptionViewModel : OptionViewModel
{
	private readonly ObservableCollection<ResourceChoice> _choices;

	public ResourceOptionViewModel(ApiOption option, ObservableCollection<ResourceChoice> choices) : base(option)
	{
		_choices = choices;
		Filters = option.Buffer == BufferKind.Any ? [.. Enum.GetValues<BufferKind>().Select(k => new BufferFilterViewModel(k, this))] : [];
		Filter = option.Buffer;
		choices.CollectionChanged += (_, _) => List();
		List();
	}

	public ObservableCollection<ResourceChoice> Choices => _choices;

	public IReadOnlyList<BufferFilterViewModel> Filters { get; }

	public ObservableCollection<BufferGroupViewModel> Groups { get; } = [];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsSet), nameof(Value))]
	public partial ResourceChoice? Selected { get; set; }

	[ObservableProperty]
	public partial bool IsBrowsing { get; private set; } = true;

	public event Action<ResourceChoice>? Picked;

	[ObservableProperty]
	public partial string Query { get; set; } = "";

	[ObservableProperty]
	public partial BufferKind Filter { get; set; }

	[ObservableProperty]
	public partial string Count { get; private set; } = "";

	public override bool IsSet => Selected is not null;

	public override string? Value => Selected?.Name;

	internal string? Wanted { get; private set; }

	public override string? Stored => Value ?? Wanted;

	public override void Reset(string? value = null)
	{
		Wanted = value ?? Option.Default;
		Selected = _choices.FirstOrDefault(c => c.Name.Equals(Wanted, StringComparison.OrdinalIgnoreCase));
	}

	internal void Reselect(string? name) => Reset(name);

	[RelayCommand]
	private void Pick(ResourceChoice choice)
	{
		Selected = choice;
		Picked?.Invoke(choice);
	}

	[RelayCommand]
	private void Change() => IsBrowsing = true;

	partial void OnSelectedChanged(ResourceChoice? value) => IsBrowsing = value is null;

	partial void OnQueryChanged(string value) => List();

	partial void OnFilterChanged(BufferKind value)
	{
		foreach (var filter in Filters)
			filter.Changed();

		List();
	}

	private void List()
	{
		var ofKind = _choices.Where(c => Filter == BufferKind.Any || c.Kind == Filter).ToList();
		var query = Query.Trim();
		var matches = ofKind.Where(c => Matches(c, query)).ToList();
		var groups = matches.GroupBy(c => c.Mod).ToList();

		Groups.Clear();
		foreach (var group in groups)
			Groups.Add(new BufferGroupViewModel(group.Key, [.. group], query.Length > 0 || groups.Count == 1));

		Count = query.Length > 0 ? $"{matches.Count} of {ofKind.Count}" : $"{ofKind.Count}";
	}

	private static bool Matches(ResourceChoice choice, string query) =>
		query.Length == 0
		|| choice.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
		|| choice.Mod.Contains(query, StringComparison.OrdinalIgnoreCase);
}
