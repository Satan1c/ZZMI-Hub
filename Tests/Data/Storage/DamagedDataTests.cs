using System.IO.Compression;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Tests.Data.Storage;

[Trait("Area", "Data")]
public sealed class DamagedDataTests : IDisposable
{
	private const int HeaderLength = 5;

	private readonly StoredData _files = new();
	private byte[]? _header;

	[Fact]
	public void A_file_cut_short_anywhere_is_refused()
	{
		var whole = Whole();

		Assert.All(Enumerable.Range(0, whole.Length), length => AssertRefused(whole[..length]));
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[InlineData(4)]
	public void A_file_from_before_the_first_release_is_refused(byte format)
	{
		var bytes = Whole();
		bytes[HeaderLength - 1] = format;

		AssertRefused(bytes);
	}

	[Fact]
	public void Bytes_after_the_data_are_refused() => AssertRefused([.. Whole(), 0]);

	[Fact]
	public void A_small_file_that_unpacks_to_a_huge_one_is_refused() => AssertRefused(Pack(new byte[80 * 1024 * 1024]));

	[Fact]
	public void Damage_inside_the_data_never_crashes_the_app()
	{
		var payload = Unpack(Whole());

		foreach (var position in Enumerable.Range(0, payload.Length))
		{
			foreach (byte damage in (byte[])[1, 0x80, 0xff])
			{
				payload[position] ^= damage;
				LoadOrRefuse(Pack(payload));
				payload[position] ^= damage;
			}
		}
	}

	[Theory]
	[InlineData("")]
	[InlineData("not data")]
	[InlineData("{")]
	[InlineData("[]")]
	[InlineData("""{"characters": null}""")]
	[InlineData("""{"characters": [null]}""")]
	[InlineData("""{"characters": [{"name": null}]}""")]
	[InlineData("""{"characters": [{"name": "Rhea", "versions": [{"components": [null]}]}]}""")]
	[InlineData("""{"characters": [{"name": "Rhea", "versions": [{"components": [{"parts": [null]}]}]}]}""")]
	[InlineData("""{"characters": [{"name": "Rhea", "transitions": [null]}]}""")]
	[InlineData("""{"characters": [{"name": "Rhea", "lods": [{"components": [null]}]}]}""")]
	[InlineData("""{"characters": [{"name": "Rhea", "textures": {"Hair": {"d0d00001": null}}}]}""")]
	public void Json_that_is_no_fixer_data_is_refused(string json) => Assert.Equal(MessageCode.FixerDataWrongFormat, Refusal(() => _files.Load(json)));

	[Fact]
	public void Json_without_data_is_said_to_be_empty() => Assert.Equal(MessageCode.Empty, Refusal(() => _files.Load("null")));

	[Theory]
	[InlineData("2024-01-15", "yesterday")]
	[InlineData("2024-01-15", "2024-13-15")]
	[InlineData("2024-01-15", "2024-01-15Tnoon")]
	[InlineData("aa79f0b24de8707d", "")]
	[InlineData("aa79f0b24de8707d", "0xaa79")]
	[InlineData("aa79f0b24de8707d", "aa79f0b24de8707d0")]
	public void A_malformed_value_in_json_is_refused(string value, string malformed) =>
		Assert.Equal(MessageCode.FixerDataWrongFormat, Refusal(() => _files.Load(StoredData.With(value, malformed))));

	public void Dispose() => _files.Dispose();

	private byte[] Whole() => _files.Binary(_files.Load(StoredData.Full));

	private void AssertRefused(byte[] bytes) => Assert.Equal(MessageCode.FixerDataWrongFormat, Refusal(() => _files.Load(bytes)));

	private static MessageCode Refusal(Action load) => Assert.Throws<MessageException>(load).Payload.Code;

	private void LoadOrRefuse(byte[] bytes)
	{
		try
		{
			_files.Load(bytes);
		}
		catch (MessageException)
		{
			// Ignored: an error message of the app is as good an answer as loading the data.
		}
	}

	private static byte[] Unpack(byte[] file)
	{
		using var payload = new MemoryStream();
		using var packed = new BrotliStream(new MemoryStream(file, HeaderLength, file.Length - HeaderLength), CompressionMode.Decompress);
		packed.CopyTo(payload);

		return payload.ToArray();
	}

	private byte[] Pack(byte[] payload)
	{
		using var file = new MemoryStream();
		file.Write(_header ??= Whole()[..HeaderLength]);

		using (var packed = new BrotliStream(file, CompressionLevel.Fastest, leaveOpen: true))
			packed.Write(payload);

		return file.ToArray();
	}
}
