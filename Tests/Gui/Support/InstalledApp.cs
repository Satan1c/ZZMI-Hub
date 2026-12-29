using System.Text;
using ZZMI_Hub.Core.Updates;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Gui.ViewModels.Updates;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class InstalledApp : IDisposable
{
	public const string Repository = "me/hub";
	public const string NewVersion = "1.0.1";
	public const string New = "new";
	private const string Asset = "ZZMI-Hub-GUI-win-x64.exe";
	public const string Old = "old";

	private readonly TempFolder _folder = new();

	public InstalledApp() => File.WriteAllText(Files.Program, Old);

	public static string AssetUrl => FakeGitHub.AssetUrl(Repository, NewVersion, Asset);

	public FakeGitHub GitHub { get; } = new();

	public ProgramFiles Files => new(Path.Combine(_folder.Path, "My hub.exe"));

	public string Program => File.ReadAllText(Files.Program);

	public bool IsUntouched => Program == Old && Directory.EnumerateFileSystemEntries(_folder.Path).All(path => path == Files.Program || path == Files.Lock);

	public void Publish(string version = NewVersion) => GitHub.PublishSigned(Repository, version, (Asset, Encoding.UTF8.GetBytes(New)));

	public AppUpdateViewModel Open(IRestartHost? host = null, bool isReleased = true, TimeSpan startLimit = default) => new()
	{
		Releases = new AppReleases(GitHub.Client, keys: SigningKey.Known),
		Program = new RunningProgram(Files.Program, "win-x64", isReleased),
		Repository = Repository,
		Version = "1.0.0",
		StartLimit = startLimit,
		RestartHost = host,
	};

	public async Task<AppUpdateViewModel> Offer(IRestartHost? host = null, TimeSpan startLimit = default)
	{
		Publish();
		var model = Open(host, startLimit: startLimit);
		await model.CheckCommand.ExecuteAsync(null);

		return model;
	}

	public void Dispose() => _folder.Dispose();
}
