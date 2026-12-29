using System.Text.Json;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage;

namespace ZZMI_Hub.Data.FixerData;

public static class FixerDataStore
{
	public const string DefaultFileName = "ZZMI-FixerData" + FixerDataFormats.BinaryExtension;
	public const string DebugFileName = "ZZMI-FixerData" + FixerDataFormats.JsonExtension;

	public static FixerDatabase Load(string path)
	{
		using var stream = File.OpenRead(path);
		var database = ReadAny(stream, path);

		if (database.Schema > FixerDatabase.CurrentSchema)
			throw new MessageException(MessageCode.FormatTooNew, database.Schema, FixerDatabase.CurrentSchema);

		return database;
	}

	public static FixerDataUsage? Save(this FixerDatabase database, string path, FixerDataFormat? format = null)
	{
		if ((format ?? FixerDataFormats.FromPath(path)) == FixerDataFormat.Binary)
		{
			File.WriteAllBytes(path, BinaryFixerDataWriter.Write(database, out var usage));
			return usage;
		}

		using var stream = File.Create(path);
		JsonSerializer.Serialize(stream, database, FixerDataJson.Default.FixerDatabase);
		return null;
	}

	public static string Fingerprint(List<ComponentSnapshot> components) =>
		JsonSerializer.Serialize(components, FixerDataJson.Default.ListComponentSnapshot);

	public static string? Locate(string? explicitPath = null)
	{
		if (!string.IsNullOrEmpty(explicitPath))
			return File.Exists(explicitPath) ? Path.GetFullPath(explicitPath) : null;

		return new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory, AppFolders.Data }
			.SelectMany(dir => new[] { Path.Combine(dir, DefaultFileName), Path.Combine(dir, DebugFileName) })
			.FirstOrDefault(File.Exists);
	}

	public static string Wanted(string? explicitPath) => string.IsNullOrEmpty(explicitPath) ? DefaultFileName : explicitPath;

	private static FixerDatabase ReadAny(Stream stream, string path)
	{
		try
		{
			return IsBinary(stream) ? BinaryFixerDataReader.Read(stream) : LoadJson(stream, path);
		}
		catch (Exception exception) when (exception is InvalidDataException or JsonException)
		{
			throw new MessageException(MessageCode.FixerDataWrongFormat);
		}
	}

	private static bool IsBinary(Stream stream)
	{
		Span<byte> header = stackalloc byte[4];
		var read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
		stream.Position = 0;
		return BinaryFixerDataReader.IsBinary(header[..read]);
	}

	private static FixerDatabase LoadJson(Stream stream, string path) =>
		WithoutNulls(JsonSerializer.Deserialize(stream, FixerDataJson.Default.FixerDatabase)
			?? throw new MessageException(MessageCode.Empty, Path.GetFileName(path)));

	private static FixerDatabase WithoutNulls(FixerDatabase database)
	{
		try
		{
			ModelGuard.Check(database);
		}
		catch (MissingValueException exception)
		{
			throw new JsonException(exception.Message, exception);
		}

		return database;
	}
}
