using System.Text.Json;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tests.App;

internal sealed record ReportedMessage(ReportLevel Level, MessageCode Code, string Facts, string? Entry = null);

internal static class RunReport
{
	public static List<ReportedMessage> Read(string json)
	{
		using var document = JsonDocument.Parse(json);
		var report = document.RootElement;

		if (report.TryGetProperty("error", out var error))
			return [Message(ReportLevel.Error, error, "")];

		var mods = report.GetProperty("mods").EnumerateArray();

		return
		[
			.. report.GetProperty("notes").EnumerateArray().Select(note => Message(ReportLevel.Info, note, "")),
			.. mods.SelectMany(mod => mod.GetProperty("entries").EnumerateArray().Select(entry => OfMod(mod, entry))),
		];
	}

	private static ReportedMessage OfMod(JsonElement mod, JsonElement entry)
	{
		var level = Enum.Parse<ReportLevel>(entry.GetProperty("level").GetString()!);
		var message = entry.GetProperty("message");
		var subject = Subject(entry);

		return Message(level, message, subject) with { Entry = mod.GetProperty("path").GetString() + message + subject };
	}

	private static ReportedMessage Message(ReportLevel level, JsonElement message, string subject)
	{
		var code = Code(message);
		var arguments = message.GetProperty("args").EnumerateArray().Select(a => a.GetString());
		var cause = message.TryGetProperty("cause", out var because) ? $" because {Code(because)}" : "";

		return new ReportedMessage(level, code, subject.Length == 0 ? "" : string.Join(' ', [$"{subject}: {code}", .. arguments]) + cause);
	}

	private static MessageCode Code(JsonElement message) => (MessageCode)message.GetProperty("code").GetInt32();

	private static string Subject(JsonElement entry) => entry.TryGetProperty("subject", out var subject) ? subject.GetString()! : "";
}