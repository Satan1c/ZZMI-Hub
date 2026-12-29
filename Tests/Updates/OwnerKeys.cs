namespace ZZMI_Hub.Tests.Updates;

public sealed class OwnerKeys : IDisposable
{
	private readonly Lazy<OwnerDesk> _desk = new(Create);

	public void Dispose()
	{
		if (_desk.IsValueCreated)
			_desk.Value.Dispose();
	}

	internal void CopyTo(OwnerDesk desk)
	{
		CopyFiles(_desk.Value.PrivateKeys, desk.PrivateKeys);
		CopyFiles(_desk.Value.PublicKeys, desk.PublicKeys);
	}

	private static OwnerDesk Create()
	{
		var desk = new OwnerDesk();
		Assert.Equal(0, desk.Run(OwnerDesk.CreateKeys).ExitCode);

		return desk;
	}

	private static void CopyFiles(string source, string target)
	{
		Directory.CreateDirectory(target);
		foreach (var path in Directory.EnumerateFiles(source))
			File.Copy(path, Path.Combine(target, Path.GetFileName(path)));
	}
}
