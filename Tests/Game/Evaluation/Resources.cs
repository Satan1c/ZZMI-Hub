using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Game.Evaluation;

internal sealed class Resources(ModSections mod)
{
	public const string Nothing = "nothing";
	public const string FlatNormal = "flat normal";
	public const string Black = "black";

	private const int IndexSize = 4;
	private const int ShortIndexSize = 2;

	private static readonly Dictionary<string, string> Loaders = new(StringComparer.OrdinalIgnoreCase)
	{
		[@"Resource\ZZMI\FlatNormalMap"] = FlatNormal,
		[@"Resource\ZZMI\EmptyGlowMap"] = Black,
	};

	private static readonly Dictionary<string, byte[]> Pictures = new[] { FlatNormal, Black }.ToDictionary(kind => kind, SampleFiles.Make);

	public string? Shown(string value, string space)
	{
		var name = value.Split(' ')[^1];
		if (name.Equals("null", StringComparison.OrdinalIgnoreCase))
			return Nothing;

		if (Loaders.TryGetValue(name, out var picture))
			return picture;

		if (mod.Find(name, space) is not { } resource)
			return null;

		return File(resource) is { } file ? ShownFile(file) : resource.Name;
	}

	public int? IndexCount(string value, string space)
	{
		if (mod.Find(value.Split(' ')[^1], space) is not { } resource || File(resource) is not { } file || !mod.Files.TryGetValue(file, out var content))
			return null;

		var isShort = resource.Setting("format")?.Contains("R16", StringComparison.OrdinalIgnoreCase) == true;

		return content.Length / (isShort ? ShortIndexSize : IndexSize);
	}

	private static string? File(ModSection resource) =>
		resource.Setting("filename") is { } name ? resource.Folder + name.Replace('\\', '/').Replace("./", "", StringComparison.Ordinal) : null;

	private string ShownFile(string file) =>
		mod.Files.TryGetValue(file, out var content)
			? Pictures.FirstOrDefault(p => content.AsSpan().SequenceEqual(p.Value)).Key ?? file
			: file;
}
