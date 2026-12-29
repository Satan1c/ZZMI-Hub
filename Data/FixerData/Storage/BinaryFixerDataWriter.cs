using System.IO.Compression;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

namespace ZZMI_Hub.Data.FixerData.Storage;

internal static class BinaryFixerDataWriter
{
	public static byte[] Write(FixerDatabase database, out FixerDataUsage usage, long budget = FixerDataLimits.MaxElements)
	{
		var payload = Payload(database, budget);
		var file = Pack(payload);
		usage = new FixerDataUsage(file.Length - BinaryLayout.HeaderLength, payload.Length, ModelSize.Of(database));

		return file;
	}

	public static ByteSink Payload(FixerDatabase database, long budget = FixerDataLimits.MaxElements)
	{
		CheckModel(database);
		CheckSize(database, budget);

		var tables = Gatherer.Gather(database);
		var streams = new WriteStreams();
		new DatabaseEncoder(tables, streams).Write(database);

		var payload = new ByteSink();
		FixerTableStorage.Write(tables, payload);
		streams.WriteTo(payload);

		return payload;
	}

	private static void CheckModel(FixerDatabase database)
	{
		try
		{
			ModelGuard.Check(database);
		}
		catch (MissingValueException exception)
		{
			throw Unstorable.Because(exception.What, null);
		}
	}

	private static void CheckSize(FixerDatabase database, long budget)
	{
		var size = ModelSize.Of(database);
		if (size > budget)
			throw Unstorable.Because($"number of parts, textures and layout elements (at most {budget})", size);
	}

	public static byte[] Pack(ByteSink payload)
	{
		using var file = new MemoryStream();
		file.Write(BinaryLayout.Magic);
		file.WriteByte(BinaryLayout.Version);

		using (var compressed = new BrotliStream(file, CompressionLevel.SmallestSize, leaveOpen: true))
			compressed.Write(payload.ToArray());

		return file.ToArray();
	}
}
