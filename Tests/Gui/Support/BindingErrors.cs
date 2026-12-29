using Avalonia.Logging;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class BindingErrors : ILogSink, IDisposable
{
	private readonly ILogSink? _before = Logger.Sink;
	private readonly List<string> _found = [];

	public BindingErrors() => Logger.Sink = this;

	public IReadOnlyList<string> Found => _found;

	public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning && area == LogArea.Binding;

	public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Log(level, area, source, messageTemplate, []);

	public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
	{
		if (IsEnabled(level, area))
			_found.Add($"{messageTemplate} [{string.Join(", ", propertyValues)}] on {source}");
	}

	public void Dispose() => Logger.Sink = _before;
}
