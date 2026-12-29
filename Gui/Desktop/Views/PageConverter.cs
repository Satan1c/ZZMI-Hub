using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using ZZMI_Hub.Gui.ViewModels;

namespace ZZMI_Hub.Gui.Desktop.Views;

public sealed class PageConverter : IValueConverter
{
	public static PageConverter Instance { get; } = new();

	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Equals(value, parameter);

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is true ? parameter : BindingOperations.DoNothing;
}
