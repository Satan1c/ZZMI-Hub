using System.Text;

namespace ZZMI_Hub.Tests.Cases;

internal sealed class FileSet : SortedDictionary<string, byte[]>
{
	public FileSet() : base(StringComparer.Ordinal)
	{
	}

	private FileSet(IEnumerable<KeyValuePair<string, byte[]>> files) : this()
	{
		foreach (var (path, content) in files)
			this[path] = content;
	}

	public static FileSet Read(string folder) =>
		new(Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
			.Select(file => KeyValuePair.Create(Path.GetRelativePath(folder, file).Replace('\\', '/'), File.ReadAllBytes(file))));

	public FileSet With(IEnumerable<KeyValuePair<string, byte[]>> files) => new(this.Concat(files));

	public FileSet Without(Func<string, bool> path) => new(this.Where(file => !path(file.Key)));

	public FileSet ChangedFrom(FileSet original) =>
		new(this.Where(file => !original.TryGetValue(file.Key, out var before) || !before.AsSpan().SequenceEqual(file.Value)));

	public void Write(string folder)
	{
		foreach (var (path, content) in this)
		{
			var file = Path.Combine(folder, path);
			Directory.CreateDirectory(Path.GetDirectoryName(file)!);
			File.WriteAllBytes(file, content);
		}
	}

	public static void AssertEqual(FileSet expected, FileSet actual)
	{
		Assert.Equal(expected.Keys, actual.Keys);

		foreach (var (path, content) in expected)
		{
			if (path.EndsWith(".ini", StringComparison.OrdinalIgnoreCase))
				Assert.Equal($"{path}\n{Encoding.UTF8.GetString(content)}", $"{path}\n{Encoding.UTF8.GetString(actual[path])}");

			Assert.True(content.AsSpan().SequenceEqual(actual[path]), $"{path} has other bytes.");
		}
	}
}
