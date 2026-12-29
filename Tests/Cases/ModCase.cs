using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Cases;

internal sealed class ModCase
{
	private readonly string _folder;

	private ModCase(string name, string folder)
	{
		Name = name;
		_folder = folder;
		Settings = CaseSettings.Read(folder);
	}

	public string Name { get; }

	public CaseSettings Settings { get; }

	private string ExpectedFolder => Path.Combine(_folder, "expected");

	public static ModCase Load(string name) => new(name, Path.Combine(ModCases.Folder, name));

	public FileSet Input()
	{
		var written = BufferText.Decode(FileSet.Read(Path.Combine(_folder, "mod")));

		return written.With(Settings.Files.Select(f => KeyValuePair.Create(f.Key, SampleFiles.Make(f.Value))));
	}

	public FileSet Expected() => Input().With(BufferText.Decode(WrittenExpected()));

	public void WriteExpected(FileSet result)
	{
		var changed = result.ChangedFrom(Input());
		var described = changed.Without(BufferText.IsBuffer).With(changed.Where(f => BufferText.IsBuffer(f.Key)).Select(Described));

		if (Directory.Exists(ExpectedFolder))
			Directory.Delete(ExpectedFolder, recursive: true);

		described.Write(ExpectedFolder);
	}

	public InstalledMod Install() => new(this);

	private FileSet WrittenExpected() => Directory.Exists(ExpectedFolder) ? FileSet.Read(ExpectedFolder) : [];

	private KeyValuePair<string, byte[]> Described(KeyValuePair<string, byte[]> buffer)
	{
		var name = BufferText.DescriptionOf(buffer.Key);
		if (!WrittenExpected().TryGetValue(name, out var description))
			throw new InvalidOperationException($"Write expected/{name} with its first line, the layout that {buffer.Key} is to have.");

		return KeyValuePair.Create(name, BufferText.Describe(buffer.Value, BufferText.LayoutOf(description)));
	}
}
