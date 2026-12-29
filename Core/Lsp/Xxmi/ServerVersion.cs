using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Lsp.Runtime;

namespace ZZMI_Hub.Core.Lsp.Xxmi;

internal static partial class ServerVersion
{
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

	public static async Task<string?> Read(XxmiHost host, CancellationToken cancel)
	{
		var result = await host.Run(host.ServerPath, ["--version"], Timeout, cancel);

		return result.Succeeded ? Parse(result.Output) : null;
	}

	public static string? Parse(string output) => Number().Match(output) is { Success: true } match ? match.Value : null;

	[GeneratedRegex(@"\d+\.\d+\.\d+(?:[-+][0-9A-Za-z.+-]+)?")]
	private static partial Regex Number();
}
