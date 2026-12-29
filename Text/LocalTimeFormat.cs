using System.Globalization;

namespace ZZMI_Hub.Text;

public sealed class LocalTimeFormat : IFormatProvider, ICustomFormatter
{
	public static readonly LocalTimeFormat Instance = new();

	public object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : null;

	public string Format(string? format, object? arg, IFormatProvider? formatProvider) =>
		format == "local" && DateTimeOffset.TryParse(arg as string, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time)
			? time.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)
			: null!;
}
