using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Data.Assets;

internal sealed class GeneratedData(Action<DataGenerator> fill, params string[] options)
{
	private readonly Lazy<(FixerDatabase Database, RunOutcome Run)> _result = new(() => Generate(fill, options));

	public FixerDatabase Database => _result.Value.Database;

	public string Progress => _result.Value.Run.Output;

	public CharacterHistory this[string character] => Assert.Single(Database.Characters, history => history.Name == character);

	public ComponentSnapshot Latest(string character, string component = "Hair") =>
		Assert.Single(this[character].Latest().Components, snapshot => snapshot.Name == component);

	private static (FixerDatabase, RunOutcome) Generate(Action<DataGenerator> fill, string[] options)
	{
		using var generator = new DataGenerator();
		fill(generator);

		var run = generator.Run(options);

		return (generator.Load(), run);
	}
}
