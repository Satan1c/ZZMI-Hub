using System.Text;
using System.Text.Json;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Xxmi;

internal static class Handshake
{
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
	private const string Initialize = """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"processId":null,"rootUri":null,"capabilities":{},"clientInfo":{"name":"ZZMI-Hub"}}}""";
	private const string Initialized = """{"jsonrpc":"2.0","method":"initialized","params":{}}""";
	private const string Shutdown = """{"jsonrpc":"2.0","id":2,"method":"shutdown"}""";
	private const string Exit = """{"jsonrpc":"2.0","method":"exit"}""";

	public static async Task<ServerCheck> Run(XxmiHost host, CancellationToken cancel)
	{
		var result = await host.Talk(host.ServerPath, ["--stdio"], Input(), Timeout, cancel);
		if (Bodies(Encoding.UTF8.GetBytes(result.Output)).Any(IsInitializeResult))
			return new ServerCheck(true, Message.Of(MessageCode.LspServerWorking));

		var failed = Message.Of(MessageCode.LspServerNotWorking);

		return new ServerCheck(false, result.Succeeded ? failed : failed with { Cause = result.Detail });
	}

	private static byte[] Input() => [.. Frame(Initialize), .. Frame(Initialized), .. Frame(Shutdown), .. Frame(Exit)];

	private static byte[] Frame(string json) =>
		Encoding.UTF8.GetBytes($"Content-Length: {Encoding.UTF8.GetByteCount(json)}\r\n\r\n{json}");

	private static IEnumerable<string> Bodies(byte[] output)
	{
		var rest = output.AsMemory();

		while (rest.Span.IndexOf("\r\n\r\n"u8) is >= 0 and var end
			&& ContentLength(Encoding.ASCII.GetString(rest.Span[..end])) is { } length
			&& rest.Length >= end + 4 + length)
		{
			yield return Encoding.UTF8.GetString(rest.Span.Slice(end + 4, length));
			rest = rest[(end + 4 + length)..];
		}
	}

	private static int? ContentLength(string headers) => headers
		.Split("\r\n")
		.Select(line => line.Split(':', 2))
		.Where(parts => parts.Length == 2 && parts[0].Trim().Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
		.Select(parts => int.TryParse(parts[1], out var length) ? length : (int?)null)
		.FirstOrDefault();

	private static bool IsInitializeResult(string body)
	{
		try
		{
			using var document = JsonDocument.Parse(body);
			var message = document.RootElement;

			return message.ValueKind == JsonValueKind.Object
				&& message.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.Number && id.TryGetInt32(out var number) && number == 1
				&& message.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.Object
				&& result.TryGetProperty("capabilities", out var capabilities) && capabilities.ValueKind == JsonValueKind.Object;
		}
		catch (JsonException)
		{
			return false;
		}
	}
}
