using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Data.Assets;

internal sealed class DataGenerator : IDisposable
{
	private readonly TempFolder _output = new();

	public LocalRepository Assets { get; } = new();

	public LocalRepository Lods { get; } = new();

	public string Output => Path.Combine(_output.Path, "data.bin");

	public static string FileOf(string character, string file = "hash.json") => $"PlayerCharacterData/{character}/{file}";

	public DataGenerator Version(string character, string date, params DumpedComponent[] components)
	{
		Assets.Write(FileOf(character), DumpedComponent.HashJson(components)).Commit(date);

		return this;
	}

	public RunOutcome Run(params string[] options)
	{
		string[] lods = Lods.IsEmpty ? ["--no-lods"] : ["--local-lods", Lods.Import()];
		var run = HubProgram.Run(["gen-data", "--local", Assets.Import(), .. lods, "-o", Output, .. options]);
		Assert.True(run.ExitCode == 0, run.Output + run.Errors);

		return run;
	}

	public FixerDatabase Load() => FixerDataStore.Load(Output);

	public void Dispose()
	{
		Assets.Dispose();
		Lods.Dispose();
		_output.Dispose();
	}
}
