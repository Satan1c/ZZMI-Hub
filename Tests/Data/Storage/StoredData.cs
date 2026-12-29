using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Data.Storage;

internal sealed class StoredData : IDisposable
{
	private readonly TempFolder _folder = new();

	public static readonly string Full = File.ReadAllText(Fixture("Full.json"));

	public static string Fixture(string name) => Path.Combine(AppContext.BaseDirectory, "Data", "Files", name);

	public static string With(string old, string replacement)
	{
		var at = Full.IndexOf(old, StringComparison.Ordinal);
		Assert.True(at >= 0, $"Full.json has no '{old}'.");

		return Full.Remove(at, old.Length).Insert(at, replacement);
	}

	public string PathOf(string name) => Path.Combine(_folder.Path, name);

	public FixerDatabase Load(string json)
	{
		File.WriteAllText(PathOf("given.json"), json);

		return FixerDataStore.Load(PathOf("given.json"));
	}

	public FixerDatabase Load(byte[] bytes)
	{
		File.WriteAllBytes(PathOf("given.bin"), bytes);

		return FixerDataStore.Load(PathOf("given.bin"));
	}

	public byte[] Binary(FixerDatabase database)
	{
		database.Save(PathOf("saved.bin"));

		return File.ReadAllBytes(PathOf("saved.bin"));
	}

	public string Json(FixerDatabase database)
	{
		database.Save(PathOf("saved.json"));

		return File.ReadAllText(PathOf("saved.json"));
	}

	public void Dispose() => _folder.Dispose();
}
