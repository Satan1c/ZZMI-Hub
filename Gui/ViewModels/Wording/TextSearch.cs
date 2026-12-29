using System.Globalization;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Gui.ViewModels.Wording;

public static class TextSearch
{
	public static bool Matches(string search, int? code, params IEnumerable<string> texts) =>
		search.Length == 0 ||
		texts.Concat(code is { } c ? [c.ToString(CultureInfo.InvariantCulture), ((MessageCode)c).ToString()] : [])
			.Any(text => text.Contains(search, StringComparison.OrdinalIgnoreCase));
}
