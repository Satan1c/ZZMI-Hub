using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Lsp.Xxmi;

namespace ZZMI_Hub.Core.Lsp.Runtime;

internal static partial class RootPath
{
	public static string Expand(string template, XxmiHost host)
	{
		var text = template.StartsWith('~') ? host.Home + template[1..] : template;

		return Variable().Replace(text, match => match.Groups[1].Value.Equals("LOCALAPPDATA", StringComparison.OrdinalIgnoreCase)
			? host.LocalAppData
			: Environment.GetEnvironmentVariable(match.Groups[1].Value) ?? match.Value);
	}

	[GeneratedRegex("%([^%]+)%")]
	private static partial Regex Variable();
}
