using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Host;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Reads;

namespace ZZMI_Hub.Tests.Safety.Workers;

[Trait("Area", "Safety")]
public sealed partial class WorkerCountTests : IDisposable
{
	private const int Many = 8;

	private readonly OutdatedMods _mods = new();

	public void Dispose() => _mods.Dispose();

	[Theory]
	[InlineData(2)]
	[InlineData(Many)]
	public void A_run_has_the_same_result_with_any_number_of_workers(int workers)
	{
		var (report, files) = Repair(1);
		TiedLibrary.AssertHasTies(files);

		var (reportOfMany, filesOfMany) = Repair(workers);

		Assert.Equal(report, reportOfMany);
		FileSet.AssertEqual(files, filesOfMany);
	}

	[Theory]
	[InlineData(2)]
	[InlineData(Many)]
	public void An_analysis_has_the_same_result_with_any_number_of_workers(int workers)
	{
		TiedLibrary.Files.Write(_mods.Folder);

		Assert.Equal(Analyse(1), Analyse(workers));
	}

	[Fact]
	public void Many_workers_read_and_parse_each_ini_as_often_as_one() =>
		Assert.Equal(Reads(() => Repair(1)), Reads(() => Repair(Many)));

	private (string Report, FileSet Files) Repair(int workers)
	{
		Directory.Delete(_mods.Folder, recursive: true);
		TiedLibrary.Files.Write(_mods.Folder);

		var result = ModWorkspace.Open(_mods.Folder, workers: workers).Mods.Through(TiedLibrary.Steps(_mods)).Commit();
		var report = ApiRunReport.From(new RunResult(result, null, ReadOnly: false, []));

		return (JsonSerializer.Serialize(report, ApiJson.Default.ApiRunReport), WithoutTimes(_mods.Files()));
	}

	private static FileSet WithoutTimes(FileSet files) =>
		files.With(files
			.Where(file => file.Key.EndsWith("zzmi-hub-backups.txt", StringComparison.Ordinal))
			.Select(list => KeyValuePair.Create(list.Key, Encoding.UTF8.GetBytes(TimeOfEntry.Replace(Encoding.UTF8.GetString(list.Value), "$1")))));

	[GeneratedRegex("^((?:created [0-9a-f]+|changed) [0-9]+ )[0-9]+", RegexOptions.Multiline)]
	private static partial Regex TimeOfEntry { get; }

	private string Analyse(int workers)
	{
		var report = HubApi.Analyze(new ApiAnalyzeRequest { Path = _mods.Folder, DataPath = _mods.Data, Workers = workers });

		return JsonSerializer.Serialize(report, ApiJson.Default.ApiAnalysisReport);
	}

	private Dictionary<string, (int Reads, int Parses)> Reads(Action work)
	{
		using var listener = new IniListener(_mods.Folder);

		work();

		return _mods.Files().Keys
			.Where(file => file.EndsWith(".ini", StringComparison.Ordinal))
			.ToDictionary(ini => ini, ini => (listener.Reads(ini), listener.Parses(ini)));
	}
}
