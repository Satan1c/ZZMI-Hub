namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

internal sealed class WriteStreams
{
	private readonly ByteSink[] _sinks = [.. Enum.GetValues<FixerStream>().Select(_ => new ByteSink())];

	public ByteSink this[FixerStream stream] => _sinks[(int)stream];

	public void WriteTo(ByteSink payload)
	{
		foreach (var sink in _sinks)
			payload.Number(sink.Length);

		foreach (var sink in _sinks)
			payload.Append(sink);
	}
}
