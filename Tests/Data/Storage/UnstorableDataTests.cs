using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData;

namespace ZZMI_Hub.Tests.Data.Storage;

[Trait("Area", "Data")]
public sealed class UnstorableDataTests : IDisposable
{
	private readonly StoredData _files = new();

	[Theory]
	[InlineData("a0a00001", "A0A00001")]
	[InlineData("a0a00001", "a0a001")]
	[InlineData("a0a00002", "")]
	[InlineData("d0d00001", "texture1")]
	[InlineData("\"class\": \"A\"", "\"class\": \"a\"")]
	[InlineData("\"class\": \"A\"", "\"class\": \"AB\"")]
	[InlineData("\"indexCount\": 300", "\"indexCount\": 301")]
	[InlineData("\"indexCount\": 300", "\"indexCount\": -3")]
	[InlineData("\"share\": 0.625", "\"share\": -0.5")]
	[InlineData("\"share\": 0.625", "\"share\": 1e12")]
	[InlineData("\"0\": {", "\"-1\": {")]
	[InlineData("\"slot\": \"Diffuse\"", "\"slot\": \"Dif\\u0000fuse\"")]
	public void Data_the_binary_file_cannot_hold_is_refused_and_nothing_is_written(string value, string unstorable)
	{
		var database = _files.Load(StoredData.With(value, unstorable));

		var refusal = Assert.Throws<MessageException>(() => database.Save(_files.PathOf("data.bin")));

		Assert.Equal(MessageCode.FixerDataNotStorable, refusal.Payload.Code);
		Assert.False(File.Exists(_files.PathOf("data.bin")));
	}

	[Fact]
	public void More_parts_than_the_app_would_read_back_are_refused()
	{
		var database = _files.Load(StoredData.Full);
		var hair = database.Characters[0].Versions[0].Components[0];
		hair.Parts = [.. Enumerable.Repeat(hair.Parts[0], 1_000_001)];

		var refusal = Assert.Throws<MessageException>(() => database.Save(_files.PathOf("data.bin")));

		Assert.Equal(MessageCode.FixerDataNotStorable, refusal.Payload.Code);
	}

	public void Dispose() => _files.Dispose();
}
