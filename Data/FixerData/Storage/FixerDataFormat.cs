namespace ZZMI_Hub.Data.FixerData.Storage;

public enum FixerDataFormat
{
	Binary,
	Json,
}

public static class FixerDataFormats
{
	public const string BinaryExtension = ".bin";
	public const string JsonExtension = ".json";

	public static FixerDataFormat FromPath(string path) =>
		Path.GetExtension(path).Equals(JsonExtension, StringComparison.OrdinalIgnoreCase) ? FixerDataFormat.Json : FixerDataFormat.Binary;
}
