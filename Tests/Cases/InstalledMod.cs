using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cases;

internal sealed class InstalledMod : IDisposable
{
	private const string ModFolderPlaceholder = "{mod}";
	private const string RecordName = "zzmi-hub-backups.txt";

	private readonly TempFolder _install = new();
	private readonly CaseSettings _settings;
	private readonly string _mod;

	public InstalledMod(ModCase modCase)
	{
		_settings = modCase.Settings;
		_mod = Path.Combine(_install.Path, "Mods", Path.GetFileName(modCase.Name));

		SampleInstall.Write(_install.Path);
		modCase.Input().Write(_mod);
	}

	public string PathOf(string file) => Path.Combine(_mod, file);

	public RunOutcome Run(params string[] more) => Run(_settings.Tools, more);

	public RunOutcome Run(IEnumerable<string> tools, params string[] more) => HubProgram.Run(Arguments(tools, more));

	public RunOutcome RunIn(HubProcess process) => process.Run(Arguments(_settings.Tools, []));

	public RunOutcome Restore() => HubProgram.Run("restore", _mod);

	public FileSet Everything() => FileSet.Read(_mod);

	public FileSet Files() => Everything().Without(IsBackup);

	public void Dispose() => _install.Dispose();

	private string[] Arguments(IEnumerable<string> tools, string[] more) =>
		["run", string.Join(',', tools), Path.Combine(_mod, _settings.Target), "--json", "--data", SampleInstall.DataOf(_install.Path, _settings.Data), .. _settings.Options.Select(o => o.Replace(ModFolderPlaceholder, _mod, StringComparison.Ordinal)), .. more];

	private static bool IsBackup(string path) =>
		path.EndsWith(BackupStore.Extension, StringComparison.Ordinal) || Path.GetFileName(path) == RecordName;
}
