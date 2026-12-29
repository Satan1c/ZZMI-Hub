using System.Diagnostics.Tracing;

namespace ZZMI_Hub.Core.Ini;

[EventSource(Name = "ZZMI-Hub-Ini")]
public sealed class IniEvents : EventSource
{
	private const int ReadId = 1;
	private const int ParsedId = 2;

	public static readonly IniEvents Log = new();

	private IniEvents()
	{
	}

	[Event(ReadId)]
	public void Read(string path) => WriteEvent(ReadId, path);

	[Event(ParsedId)]
	public void Parsed(string path) => WriteEvent(ParsedId, path);
}
