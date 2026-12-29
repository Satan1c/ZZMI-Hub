namespace ZZMI_Hub.Gui.Themes;

public sealed record ElementFont(string Role, string? Family, int Weight, bool Italic, bool Upper, double Size, double Shift);

public static class ThemeFonts
{
	public static string? RoleFamily(this Theme theme, string role) => theme.Optional($"fonts.role.{role}.family");

	public static ElementFont For(this Theme theme, FontElement element)
	{
		var prefix = $"fonts.element.{element.Id}";
		var role = theme.Text($"{prefix}.role");
		var rolePrefix = $"fonts.role.{role}";

		return new ElementFont(
			role,
			theme.Optional($"{prefix}.family") ?? theme.RoleFamily(role),
			(int)(theme.OptionalNumber($"{prefix}.weight") ?? theme.Number($"{rolePrefix}.weight")),
			theme.OptionalSwitch($"{prefix}.italic") ?? theme.Switch($"{rolePrefix}.italic"),
			theme.OptionalSwitch($"{prefix}.upper") ?? theme.Switch($"{rolePrefix}.upper"),
			theme.Number($"{prefix}.size"),
			theme.Number($"{rolePrefix}.shift"));
	}
}
