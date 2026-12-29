using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Tools;

public abstract class OptionViewModel(ApiOption option) : ObservableObject
{
	public ApiOption Option { get; } = option;

	public string Name => Option.Name;

	public string Key { get; private init; } = option.Name;

	public string Description => Option.Description;

	public abstract bool IsSet { get; }

	public abstract string? Value { get; }

	public abstract void Reset(string? value = null);

	public virtual string? Stored => Value;

	public virtual void Restore(string stored) => Reset(stored);

	public static OptionViewModel For(string tool, ApiOption option, ObservableCollection<ResourceChoice> resources)
	{
		var key = $"{tool}.{option.Name}";

		return option.Kind switch
		{
			ToolOptionKind.Flag => new FlagOptionViewModel(option) { Key = key },
			ToolOptionKind.Choice when ToolOption.IsSwitchOf(option.Kind, option.Choices) => new SwitchOptionViewModel(option) { Key = key },
			ToolOptionKind.Choice => new ChoiceOptionViewModel(option) { Key = key },
			ToolOptionKind.Resource => new ResourceOptionViewModel(option, resources) { Key = key },
			ToolOptionKind.Layout => new LayoutOptionViewModel(option) { Key = key },
			ToolOptionKind.Mapping => new MappingOptionViewModel(option) { Key = key },
			_ => new TextOptionViewModel(option) { Key = key },
		};
	}
}

public abstract partial class ToggleOptionViewModel(ApiOption option) : OptionViewModel(option)
{
	[ObservableProperty]
	public partial bool IsOn { get; set; }
}

public sealed class FlagOptionViewModel(ApiOption option) : ToggleOptionViewModel(option)
{
	public override bool IsSet => IsOn;

	public override string? Value => null;

	public override void Reset(string? value = null) => IsOn = value is not null;

	public override string? Stored => IsOn ? "on" : "off";

	public override void Restore(string stored) => IsOn = stored == "on";
}

public sealed partial class ChoiceOptionViewModel(ApiOption option) : OptionViewModel(option)
{
	public IReadOnlyList<string> Choices => Option.Choices ?? [];

	[ObservableProperty]
	public partial string? Selected { get; set; } = option.Default;

	public override bool IsSet => Selected is not null;

	public override string? Value => Selected;

	public override void Reset(string? value = null) =>
		Selected = Choices.FirstOrDefault(c => c.Equals(value ?? Option.Default, StringComparison.OrdinalIgnoreCase));
}

public sealed partial class TextOptionViewModel(ApiOption option) : OptionViewModel(option)
{
	[ObservableProperty]
	public partial string Text { get; set; } = option.Default ?? "";

	public override bool IsSet => !string.IsNullOrWhiteSpace(Text);

	public override string? Value => Text.Trim();

	public override void Reset(string? value = null) => Text = value ?? Option.Default ?? "";
}
