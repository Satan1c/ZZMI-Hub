using System.Collections.Concurrent;
using System.Diagnostics.Tracing;

namespace ZZMI_Hub.Tests.Safety.Reads;

internal sealed class IniListener(string folder) : EventListener
{
	private readonly ConcurrentQueue<(string Event, string File)> _events = new();

	public int Reads(string ini) => Count("Read", ini);

	public int Parses(string ini) => Count("Parsed", ini);

	protected override void OnEventSourceCreated(EventSource source)
	{
		if (source.Name == "ZZMI-Hub-Ini")
			EnableEvents(source, EventLevel.Informational);
	}

	protected override void OnEventWritten(EventWrittenEventArgs written) =>
		_events.Enqueue((written.EventName!, Path.GetRelativePath(folder, (string)written.Payload![0]!).Replace('\\', '/')));

	private int Count(string name, string ini) => _events.Count(e => e == (name, ini));
}
