using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using ZZMI_Hub.Gui.Desktop.Theming;
using ZZMI_Hub.Gui.Themes;

namespace ZZMI_Hub.Gui.Desktop.Views.Settings;

public sealed class ThemeColorConverter : IValueConverter
{
	public static ThemeColorConverter Instance { get; } = new();

	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		new SolidColorBrush(ThemeResources.Color(value as string ?? "", Theme.Plain.Text("colors.ground")));

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
