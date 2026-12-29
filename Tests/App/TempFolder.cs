using ZZMI_Hub.Core.Files;

namespace ZZMI_Hub.Tests.App;

internal sealed class TempFolder : IDisposable
{
	public string Path { get; } = Directory.CreateDirectory(System.IO.Path.Combine(AppContext.BaseDirectory, "temp", Guid.NewGuid().ToString("N"))).FullName;

	public void Dispose()
	{
		try
		{
			Folders.DeleteTree(Path);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			// Ignored: a leftover folder is harmless, and an exception here would hide the result of the test.
		}
	}
}
