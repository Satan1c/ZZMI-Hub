using System.Text.Json;
using System.Text.Json.Serialization;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cases;

internal sealed record CaseSettings
{
	public const string FileName = "case.json";

	private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
	{
		UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
		Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
	};

	public required IReadOnlyList<string> Tools { get; init; }

	public IReadOnlyList<string> Options { get; init; } = [];

	public string Target { get; init; } = "";

	public int ExitCode { get; init; }

	public IReadOnlyList<MessageCode> Messages { get; init; } = [];

	public IReadOnlyList<string>? Report { get; init; }

	public SampleData Data { get; init; } = SampleData.Characters;

	public int? MadeFor { get; init; }

	public IReadOnlyDictionary<string, string> Files { get; init; } = new Dictionary<string, string>();

	public IReadOnlyList<string> Changes { get; init; } = [];

	public IReadOnlyDictionary<CaseRule, string> OptOut { get; init; } = new Dictionary<CaseRule, string>();

	public static CaseSettings Read(string folder) =>
		JsonSerializer.Deserialize<CaseSettings>(File.ReadAllText(Path.Combine(folder, FileName)), Json)!;
}
