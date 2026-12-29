using System.Text;
using System.Text.Json.Nodes;

namespace ZZMI_Hub.Tests.Lsp.Support;

internal static class FakeServer
{
	private static readonly string[] Conversation = ["initialize", "initialized", "shutdown", "exit"];

	public static ProgramAnswer Answer(string version, IReadOnlyList<string> arguments, byte[] input) => arguments switch
	{
		["--version"] => new ProgramAnswer(0, version + "\n"),
		["--stdio"] when Methods(input).SequenceEqual(Conversation) => new ProgramAnswer(0, Frame(Initialized(1)) + Frame("""{"jsonrpc":"2.0","id":2,"result":null}""")),
		_ => new ProgramAnswer(1, Error: "Unknown request."),
	};

	public static string Frame(string message, string header = "Content-Length") =>
		$"{header}: {Encoding.UTF8.GetByteCount(message)}\r\n\r\n{message}";

	public static string Initialized(int id) =>
		"{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"result\":{\"capabilities\":{\"hoverProvider\":true}}}";

	private static List<string> Methods(byte[] input)
	{
		const string Separator = "\r\n\r\n";
		List<string> methods = [];
		var rest = Encoding.UTF8.GetString(input);

		while (rest.IndexOf(Separator, StringComparison.Ordinal) is > 0 and var end)
		{
			var length = int.Parse(rest[..end].Split(':')[1]);
			var message = JsonNode.Parse(rest.Substring(end + Separator.Length, length))!;
			methods.Add((string)message["method"]!);
			rest = rest[(end + Separator.Length + length)..];
		}

		return methods;
	}
}
