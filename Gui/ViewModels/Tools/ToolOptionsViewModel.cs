using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Tools;

public sealed partial class ToolOptionsViewModel : ObservableObject
{
	private readonly IReadOnlyList<OptionViewModel> _options;

	public ToolOptionsViewModel(ToolViewModel tool, IReadOnlyList<OptionViewModel> options, Func<ResourceChoice, BufferKind, Task<ApiLayoutSuggestion?>>? suggest = null)
	{
		(Tool, _options) = (tool, options);
		foreach (var buffer in options.OfType<ResourceOptionViewModel>())
			buffer.Picked += choice => Filling = Fill(buffer, choice, suggest);

		IsExpanded = options.Any(o => o is ResourceOptionViewModel or LayoutOptionViewModel or MappingOptionViewModel && Applies(o));

		foreach (var option in options)
			option.PropertyChanged += (_, _) => Refresh();

		Refresh();
	}

	public ToolViewModel Tool { get; }

	public ObservableCollection<OptionViewModel> Shown { get; } = [];

	public IEnumerable<OptionViewModel> Active => _options.Where(Applies);

	[ObservableProperty]
	public partial bool IsExpanded { get; set; }

	[ObservableProperty]
	public partial string Values { get; private set; } = "";

	public Task Filling { get; private set; } = Task.CompletedTask;

	[ObservableProperty]
	public partial string FillNote { get; private set; } = "";

	[ObservableProperty]
	public partial bool WaitsForBuffer { get; private set; }

	public bool Applies(OptionViewModel option)
	{
		if (Required(option) is not { } required)
			return true;

		var whileUnset = option.Option.Requires!.StartsWith('!');
		return Applies(required) && required.IsSet != whileUnset;
	}

	private OptionViewModel? Required(OptionViewModel option) =>
		option.Option.Requires is { } requires ? _options.FirstOrDefault(o => o.Name == requires.TrimStart('!')) : null;

	private async Task Fill(ResourceOptionViewModel buffer, ResourceChoice choice, Func<ResourceChoice, BufferKind, Task<ApiLayoutSuggestion?>>? suggest)
	{
		var layouts = _options.OfType<LayoutOptionViewModel>().Where(l => l.Option.Fill != LayoutFill.None).ToList();
		if (suggest is null || layouts.Count == 0)
			return;

		var kind = buffer.Option.Buffer == BufferKind.Any ? choice.Kind : buffer.Option.Buffer;
		var suggestion = await suggest(choice, kind);

		if (buffer.Selected != choice)
			return;

		if (suggestion?.Error is { } error)
		{
			FillNote = error.Sentence();
			return;
		}

		if (suggestion is null)
		{
			FillNote = Message.Of(MessageCode.LayoutNotWorkedOut).Sentence();
			return;
		}

		foreach (var layout in layouts)
			layout.Reset(layout.Option.Fill == LayoutFill.Source ? suggestion.From : suggestion.To);

		FillNote = Message.Of(MessageCode.LayoutsFilled, Words.Of(suggestion.Reason)).Sentence();
	}

	private void Refresh()
	{
		var shown = Active.ToList();
		if (!Shown.SequenceEqual(shown))
		{
			Shown.Clear();
			foreach (var option in shown)
				Shown.Add(option);
		}

		WaitsForBuffer = _options.Any(o => !Applies(o) && Required(o) is ResourceOptionViewModel { IsSet: false } buffer && Applies(buffer));

		var brief = shown.Where(o => o.IsSet && o is not (LayoutOptionViewModel or MappingOptionViewModel));
		Values = string.Join(" · ", brief.Select(o => o.Value is { } value ? $"{o.Name}: {value}" : o.Name));
	}
}
