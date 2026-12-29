using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Tools;

public sealed class ToolSettings
{
	private readonly Dictionary<string, string?> _values;
	private readonly string? _tool;

	public ToolSettings()
		: this(new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase), null)
	{
	}

	private ToolSettings(Dictionary<string, string?> values, string? tool) => (_values, _tool) = (values, tool);

	public ToolSettings For(string tool) => new(_values, tool);

	public ToolSettings Set(string name, string? value = null)
	{
		_values[name] = value;
		return this;
	}

	public ToolSettings WithDefaults(IReadOnlyDictionary<string, string>? defaults)
	{
		foreach (var (name, value) in defaults ?? new Dictionary<string, string>())
			_values.TryAdd(name, value);

		return this;
	}

	public bool Flag(string name) => TryGet(name, out _);

	public string? Value(ToolOption option) => TryGet(option.Name, out var value) ? value : option.Default;

	private bool TryGet(string name, out string? value) =>
		(_tool is not null && _values.TryGetValue($"{_tool}.{name}", out value)) || _values.TryGetValue(name, out value);

	public string Required(ToolOption option) =>
		Value(option) is { Length: > 0 } value ? value : throw new MessageException(MessageCode.OptionRequired, option.Name);

	public T Parsed<T>(ToolOption option, Func<string, T> parse)
	{
		var value = Required(option);
		try
		{
			return parse(value);
		}
		catch (MessageException exception)
		{
			throw new MessageException(Message.Of(MessageCode.OptionInvalid, option.Name).Because(exception.Payload));
		}
	}

	public string Choice(ToolOption option)
	{
		var value = Value(option) ?? throw new MessageException(MessageCode.OptionNeedsValue, option.Name);
		return option.Choices?.FirstOrDefault(c => c.Equals(value, StringComparison.OrdinalIgnoreCase))
			?? throw new MessageException(MessageCode.OptionNotAChoice, option.Name, string.Join(", ", option.Choices ?? []));
	}
}
