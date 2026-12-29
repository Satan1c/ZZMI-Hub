using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Data.Storage;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class ConvertDataTests : IDisposable
{
	private readonly TempFolder _folder = new();

	public void Dispose() => _folder.Dispose();

	[Fact]
	public void Data_goes_to_binary_and_back_unchanged()
	{
		var binary = PathOf("data.bin");
		var json = PathOf("data.json");

		Assert.Equal(0, Convert(StoredData.Fixture("Full.json"), binary).ExitCode);
		Assert.Equal(0, Convert(binary, json).ExitCode);

		Assert.True(new FileInfo(binary).Length < new FileInfo(json).Length);
		Assert.Equal(StoredData.Full.TrimEnd(), File.ReadAllText(json));
	}

	[Theory]
	[InlineData()]
	[InlineData("one.json")]
	[InlineData("one.json", "two.json", "three.json")]
	public void Anything_but_two_files_is_refused(params string[] files)
	{
		File.WriteAllText(PathOf("one.json"), StoredData.Full);

		var run = Convert([.. files.Select(PathOf)]);

		Assert.Equal(1, run.ExitCode);
		Assert.NotEmpty(run.Output);
		Assert.Equal([PathOf("one.json")], Directory.GetFiles(_folder.Path));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("no data")]
	[InlineData("""{ "schema": 999 }""")]
	public void A_file_that_is_no_usable_data_is_named_and_nothing_is_written(string? text)
	{
		var given = PathOf("given.json");
		if (text is not null)
			File.WriteAllText(given, text);

		var run = Convert(given, PathOf("data.bin"));

		Assert.Equal(1, run.ExitCode);
		Assert.Contains(given, run.Output);
		Assert.False(File.Exists(PathOf("data.bin")));
	}

	private static RunOutcome Convert(params string[] files) => HubProgram.Run(["convert-data", .. files]);

	private string PathOf(string file) => Path.Combine(_folder.Path, file);
}
