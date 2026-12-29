using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Game;

internal sealed class OutdatedMods : IDisposable
{
	public const string OldHash = "2a010000";
	public const string NewHash = "2a000000";

	public const string Ini = $"""
		[TextureOverrideVegaBodyIB]
		hash = {OldHash}
		handling = skip

		""";

	private readonly TempFolder _install = new();

	public OutdatedMods(params string[] mods)
	{
		SampleInstall.Write(_install.Path);
		Directory.CreateDirectory(Folder);

		foreach (var mod in mods)
			Write(mod, Ini);
	}

	public string Install => _install.Path;

	public string Folder => Path.Combine(_install.Path, "Mods");

	public string Data => SampleInstall.DataOf(_install.Path, SampleData.Characters);

	public string PathOf(string file) => Path.Combine(Folder, file);

	public void Write(string file, string text)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(PathOf(file))!);
		File.WriteAllText(PathOf(file), text);
	}

	public string Read(string file) => File.ReadAllText(PathOf(file));

	public bool IsUpdated(string mod) => Read(mod).Contains(NewHash, StringComparison.Ordinal);

	public FileSet Files() => FileSet.Read(Folder);

	public RunOutcome Run(string command, params string[] options) => HubProgram.Run([command, Folder, "--data", Data, .. options]);

	public void Dispose() => _install.Dispose();
}
