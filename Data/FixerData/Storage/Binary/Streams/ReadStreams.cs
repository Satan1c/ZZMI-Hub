namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

internal sealed class ReadStreams
{
	private readonly ByteCursor _payload;
	private readonly ByteCursor[] _cursors;

	public ReadStreams(ByteCursor payload, int written = int.MaxValue)
	{
		_payload = payload;
		var all = Enum.GetValues<FixerStream>();
		var lengths = all.Select(stream => (int)stream < written ? payload.Count() : 0).ToList();
		_cursors = [.. lengths.Select(payload.Take)];
	}

	public ByteCursor this[FixerStream stream] => _cursors[(int)stream];

	public void EnsureAllRead()
	{
		if (_payload.Remaining > 0 || _cursors.Any(cursor => cursor.Remaining > 0))
			throw ByteCursor.Corrupt("The fixer data has more in it than was read.");
	}
}
