using System.Globalization;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Text;

public sealed class PluralFormat : IFormatProvider, ICustomFormatter
{
	private const char Separator = '|';

	public static readonly PluralFormat Instance = new();

	public object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : null;

	public string Format(string? format, object? arg, IFormatProvider? formatProvider)
	{
		if (format is null || !format.Contains(Separator))
			return LocalTimeFormat.Instance.Format(format, arg, formatProvider);

		if (format.Split(Separator) is not [var one, var other])
			throw new FormatException($"'{format}' does not have exactly two forms");

		return Plural.Of(Number(arg, format), one, other);
	}

	private static long Number(object? arg, string format) =>
		long.TryParse(Convert.ToString(arg, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
			? number
			: throw new FormatException($"'{format}' needs a whole number, not '{arg}'");
}
