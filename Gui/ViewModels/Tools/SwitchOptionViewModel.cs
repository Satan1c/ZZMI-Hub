using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Tools;

public sealed class SwitchOptionViewModel : ToggleOptionViewModel
{
	public SwitchOptionViewModel(ApiOption option) : base(option) => Reset();

	public override bool IsSet => true;

	public override string? Value => IsOn ? "on" : "off";

	public override void Reset(string? value = null) =>
		IsOn = string.Equals(Recognised(value) ?? Option.Default, "on", StringComparison.OrdinalIgnoreCase);

	private static string? Recognised(string? value) =>
		string.Equals(value, "on", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "off", StringComparison.OrdinalIgnoreCase) ? value : null;
}
