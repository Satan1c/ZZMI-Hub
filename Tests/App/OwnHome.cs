using ZZMI_Hub.Core.Files;

namespace ZZMI_Hub.Tests.App;

internal sealed class OwnHome : IDisposable
{
	public const string Collection = "Own home";

	private readonly TempFolder _folder = new();
	private readonly string? _previous = Environment.GetEnvironmentVariable(AppFolders.HomeVariable);

	public OwnHome() => Environment.SetEnvironmentVariable(AppFolders.HomeVariable, Path);

	public string Path => _folder.Path;

	public void Dispose()
	{
		Environment.SetEnvironmentVariable(AppFolders.HomeVariable, _previous);
		_folder.Dispose();
	}
}

[CollectionDefinition(OwnHome.Collection, DisableParallelization = true)]
public sealed class OwnHomeDefinition;
