using System.Buffers;
using System.IO.Compression;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

namespace ZZMI_Hub.Data.FixerData.Storage;

internal static class BinaryFixerDataReader
{
	private const int BufferSize = 81920;

	public static bool IsBinary(ReadOnlySpan<byte> header) => header.StartsWith(BinaryLayout.Magic);

	public static FixerDatabase Read(
		Stream input,
		int maxPayload = FixerDataLimits.MaxPayloadBytes,
		int maxInput = FixerDataLimits.MaxFileBytes) =>
		Read(input, out _, maxPayload, maxInput);

	internal static FixerDatabase Read(
		Stream input,
		out long spent,
		int maxPayload = FixerDataLimits.MaxPayloadBytes,
		int maxInput = FixerDataLimits.MaxFileBytes)
	{
		Span<byte> header = stackalloc byte[BinaryLayout.HeaderLength];
		if (input.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) < header.Length)
			throw ByteCursor.Corrupt("The fixer data ends before its format number.");

		var format = header[^1];
		if (format is not (BinaryLayout.LastWithoutShared or BinaryLayout.LastWithoutTraits or BinaryLayout.Version))
			throw format > BinaryLayout.LastDevVersion
				? new MessageException(MessageCode.FormatTooNew, format, BinaryLayout.Version)
				: ByteCursor.Corrupt($"The fixer data is in format {format}, not {BinaryLayout.Version}.");

		var payload = Inflate(input, maxPayload, maxInput);

		try
		{
			var cursor = new ByteCursor(payload, 0, payload.Length);
			var tables = FixerTableStorage.Read(cursor);
			var streams = new ReadStreams(cursor, StreamsIn(format));
			var decoder = new DatabaseDecoder(tables, streams);
			var database = decoder.Read(format);
			streams.EnsureAllRead();
			spent = decoder.Spent;

			return database;
		}
		catch (ArgumentOutOfRangeException exception)
		{
			throw new InvalidDataException("A date in the fixer data is out of range.", exception);
		}
	}

	private static int StreamsIn(byte format) => format switch
	{
		BinaryLayout.LastWithoutShared => (int)FixerStream.SharedHash,
		BinaryLayout.LastWithoutTraits => (int)FixerStream.TraitComponentCount,
		_ => int.MaxValue,
	};

	private static byte[] Inflate(Stream input, int maxPayload, int maxInput)
	{
		using var rest = ReadRest(input, maxInput);

		var compressed = rest.GetBuffer().AsSpan(0, (int)rest.Length);
		using var inflated = new MemoryStream();
		// BrotliStream does not tell where the compressed data ends.
		using var decoder = new BrotliDecoder();
		var buffer = new byte[BufferSize];
		var status = OperationStatus.DestinationTooSmall;

		while (status == OperationStatus.DestinationTooSmall)
		{
			status = decoder.Decompress(compressed, buffer, out var consumed, out var written);
			compressed = compressed[consumed..];

			if (inflated.Length + written > maxPayload)
				throw ByteCursor.Corrupt("The fixer data inflates to more than any fixer data should.");

			inflated.Write(buffer, 0, written);
		}

		if (status != OperationStatus.Done)
			throw ByteCursor.Corrupt("The fixer data is damaged or ends early.");

		return compressed.IsEmpty ? inflated.ToArray() : throw ByteCursor.Corrupt("The fixer data has bytes after its compressed payload.");
	}

	private static MemoryStream ReadRest(Stream input, int maxInput)
	{
		if (input.CanSeek && input.Length - input.Position > maxInput)
			throw TooLarge();

		var rest = new MemoryStream();
		var buffer = new byte[BufferSize];

		for (var read = input.Read(buffer); read > 0; read = input.Read(buffer))
		{
			if (rest.Length + read > maxInput)
				throw TooLarge();

			rest.Write(buffer, 0, read);
		}

		return rest;
	}

	private static InvalidDataException TooLarge() => ByteCursor.Corrupt("The fixer data file is larger than any fixer data should be.");
}
