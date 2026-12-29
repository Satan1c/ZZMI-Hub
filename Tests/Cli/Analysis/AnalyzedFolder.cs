using System.Text.Json;
using System.Text.Json.Nodes;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cli.Analysis;

internal sealed class AnalyzedFolder : IDisposable
{
	private readonly TempFolder _folder = new();

	public AnalyzedFolder(params (string File, string Text)[] files)
	{
		foreach (var (file, text) in files)
			File.WriteAllText(PathOf(file), text);
	}

	public string PathOf(string file) => Path.Combine(_folder.Path, file);

	public JsonNode Report(params string[] options) => JsonNode.Parse(HubProgram.Run(["analyze", _folder.Path, .. options]).Output)!;

	public JsonNode Mod(string file, params string[] options) =>
		Report(options)["mods"]!.AsArray().Single(mod => (string?)mod!["path"] == PathOf(file))!;

	public JsonNode IdentifiedMod(string file)
	{
		var data = PathOf("data.json");
		SampleGame.Database.Save(data);

		return Mod(file, "--data", data);
	}

	public static void AssertJson(string expected, JsonNode? actual)
	{
		if (!JsonNode.DeepEquals(JsonNode.Parse(expected), actual))
			Assert.Equal(JsonNode.Parse(expected)?.ToJsonString(), actual?.ToJsonString());
	}

	public void Dispose() => _folder.Dispose();
}
