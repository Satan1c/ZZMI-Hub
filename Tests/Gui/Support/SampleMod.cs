namespace ZZMI_Hub.Tests.Gui.Support;

internal static class SampleMod
{
	public const string FileName = "mod.ini";
	public const string OldHash = "2a010001";
	public const string CurrentHash = "2a000001";

	private const string Ini = """
		[TextureOverrideVegaBodyPosition]
		hash = 2a010001
		vb0 = ResourceVegaBodyPosition

		[TextureOverrideVegaBodyBlend]
		hash = 2a010002
		vb2 = ResourceVegaBodyBlend

		[TextureOverrideVegaBodyTexcoord]
		hash = 2a010003
		vb1 = ResourceVegaBodyTexcoord

		[ResourceVegaBodyPosition]
		type = Buffer
		stride = 40
		filename = Position.buf

		[ResourceVegaBodyBlend]
		type = Buffer
		stride = 32
		filename = Blend.buf

		[ResourceVegaBodyTexcoord]
		type = Buffer
		stride = 8
		filename = Texcoord.buf

		""";

	private const int Vertices = 4;
	private static readonly (string Name, int Stride)[] Buffers = [("Position.buf", 40), ("Blend.buf", 32), ("Texcoord.buf", 8)];

	public static string Write(string folder)
	{
		Directory.CreateDirectory(folder);
		foreach (var (name, stride) in Buffers)
			File.WriteAllBytes(Path.Combine(folder, name), new byte[stride * Vertices]);

		return Write(folder, Ini);
	}

	public static string Write(string folder, string ini)
	{
		var path = Path.Combine(Directory.CreateDirectory(folder).FullName, FileName);
		File.WriteAllText(path, ini);
		return path;
	}
}
