using System.Globalization;
using Avalonia.Data.Converters;

namespace ZZMI_Hub.Gui.Desktop.Views.Tools;

public sealed class ChoiceConverter : IValueConverter
{
	public static ChoiceConverter Instance { get; } = new();

	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		(parameter as string)?.Split('|') is [var yes, var no] ? (value is true ? yes : no) : null;

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
