using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.FixerData.Storage;

namespace ZZMI_Hub.Tests.Data.Storage;

[Trait("Area", "Data")]
public sealed class DataFormatTests : IDisposable
{
	private readonly StoredData _files = new();

	[Fact]
	public void The_binary_file_keeps_everything_and_is_the_same_when_saved_again()
	{
		var saved = _files.Binary(_files.Load(StoredData.Full));

		var loaded = _files.Load(saved);

		Assert.Equal(StoredData.Full.TrimEnd(), _files.Json(loaded));
		Assert.Equal(saved, _files.Binary(loaded));
	}

	[Theory]
	[InlineData("Format5.bin", false)]
	[InlineData("Format6.bin", true)]
	public void A_file_of_an_older_app_is_read_without_what_it_did_not_have(string file, bool hasSharedHashes)
	{
		var expected = _files.Load(StoredData.Full);
		expected.Characters.ForEach(character => character.Textures.Clear());
		if (!hasSharedHashes)
			expected.SharedHashes.Clear();

		var loaded = FixerDataStore.Load(StoredData.Fixture(file));

		Assert.Equal(_files.Json(expected), _files.Json(loaded));
	}

	[Fact]
	public void The_content_tells_the_format_whatever_the_file_is_called()
	{
		var database = _files.Load(StoredData.Full);
		database.Save(_files.PathOf("binary.json"), FixerDataFormat.Binary);
		database.Save(_files.PathOf("text.bin"), FixerDataFormat.Json);

		Assert.Equal(2, FixerDataStore.Load(_files.PathOf("binary.json")).Characters.Count);
		Assert.Equal(2, FixerDataStore.Load(_files.PathOf("text.bin")).Characters.Count);
	}

	[Fact]
	public void A_file_of_a_newer_app_asks_for_a_newer_app()
	{
		var binary = _files.Binary(_files.Load(StoredData.Full));
		binary[4]++;

		Assert.Equal(MessageCode.FormatTooNew, Assert.Throws<MessageException>(() => _files.Load(binary)).Payload.Code);
		Assert.Equal(MessageCode.FormatTooNew, Assert.Throws<MessageException>(() => _files.Load(StoredData.With("\"schema\": 1", "\"schema\": 2"))).Payload.Code);
	}

	[Theory]
	[InlineData("2024-01-15")]
	[InlineData("2024-01-15T23:30:00-08:00")]
	[InlineData("2024-01-15T00:30:00+03:00")]
	public void A_version_is_from_the_day_that_was_written_whatever_the_time_zone(string date)
	{
		var database = _files.Load(StoredData.With("2024-01-15", date));

		Assert.Equal(new DateOnly(2024, 1, 15), database.Characters[0].Versions[0].Date);
	}

	[Fact]
	public void A_dhash_of_zeros_means_that_the_texture_has_none()
	{
		var database = _files.Load(StoredData.With("aa79f0b24de8707d", "0"));

		Assert.Null(database.Characters[0].Textures["Hair"]["d0d00001"].Dhash);
	}

	[Theory]
	[InlineData("\"index\": 0", "\"index\": -2147483648")]
	[InlineData("\"index\": 1", "\"index\": 2147483647")]
	[InlineData("2024-01-15", "0001-01-01")]
	[InlineData("2024-05-20", "9999-12-31")]
	[InlineData("2024-06-01T10:30:00+00:00", "2024-06-01T10:30:00-05:30")]
	[InlineData("\"name\": \"Sleeves\"", "\"name\": \"Hair\"")]
	[InlineData("\"share\": 0.625", "\"share\": 0.3333")]
	[InlineData("\"x\": -90", "\"x\": 0.001,\n\t\t\t\t\t\t\t\t\"y\": 45,\n\t\t\t\t\t\t\t\t\"z\": 180")]
	public void Unusual_values_come_back_from_the_binary_file(string usual, string unusual)
	{
		var json = StoredData.With(usual, unusual);

		var loaded = _files.Load(_files.Binary(_files.Load(json)));

		Assert.Equal(json.TrimEnd(), _files.Json(loaded));
	}

	[Fact]
	public void A_file_near_a_limit_is_reported_before_it_is_refused()
	{
		var limits = FixerDataUsage.Limits;

		var near = limits with { FileBytes = limits.FileBytes * 4 / 5, PayloadBytes = 0, Elements = limits.Elements / 2 };

		Assert.Equal([MessageCode.FixerDataNearLimit], near.NearLimits().Select(message => message.Code));
	}

	public void Dispose() => _files.Dispose();
}
