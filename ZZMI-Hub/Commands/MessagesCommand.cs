using System.Text.Encodings.Web;
using System.Text;
using System.Text.Json;
using ZZMI_Hub.Cli;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Output;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Commands;

internal sealed class MessagesCommand : ICommand
{
	public string Name => "messages";

	public string Summary => "Print every message code and its English template, as JSON for other programs";

	public string Usage => "";

	public IReadOnlyCollection<string> KnownOptions { get; } = [];

	public IReadOnlySet<string> ValuedOptions { get; } = new HashSet<string>();

	public int Run(CommandArgs args)
	{
		using var buffer = new MemoryStream();
		using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
		{
			json.WriteStartArray();
			foreach (var code in Enum.GetValues<MessageCode>())
			{
				json.WriteStartObject();
				json.WriteNumber("code", (int)code);
				json.WriteString("name", code.ToString());
				json.WriteString("template", Language.English.Template(code));
				json.WriteEndObject();
			}

			json.WriteEndArray();
		}

		Terminal.Line(Encoding.UTF8.GetString(buffer.ToArray()));
		return 0;
	}
}
