using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Json;

internal static class JsonMerge
{
	internal static readonly JsonDocumentOptions Lenient = new()
	{
		CommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
	};

	public static string Merge(string? existing, string ours, string? serverPath)
	{
		var incoming = Parse(ours)["servers"] as JsonObject ?? throw new MessageException(MessageCode.LspMergeNoServers);
		var target = string.IsNullOrWhiteSpace(existing) ? new JsonObject() : Parse(existing);
		var servers = target["servers"] switch
		{
			null => new JsonObject(),
			JsonObject current => current,
			_ => throw new MessageException(MessageCode.LspServersNotObject),
		};

		foreach (var (name, server) in incoming)
			servers[name] = Resolved(server?.DeepClone(), serverPath);

		target["servers"] = servers;

		return Write(target);
	}

	private static JsonObject Parse(string json) =>
		JsonNode.Parse(json, documentOptions: Lenient) as JsonObject ?? throw new MessageException(MessageCode.LspJsonNotObject);

	private static JsonNode? Resolved(JsonNode? server, string? serverPath)
	{
		if (serverPath is not null && server?["command"] is JsonArray { Count: > 0 } command
			&& command[0] is JsonValue first && first.TryGetValue(out string? program) && program == "xxmi-lsp")
			command[0] = serverPath;

		return server;
	}

	private static string Write(JsonObject node)
	{
		using var stream = new MemoryStream();
		using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
			node.WriteTo(writer);

		return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
	}
}
