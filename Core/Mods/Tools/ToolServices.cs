namespace ZZMI_Hub.Core.Mods.Tools;

public sealed class ToolServices
{
	private readonly Dictionary<Type, Lazy<object>> _services = [];

	public ToolServices Add<T>(Func<T> create) where T : class
	{
		_services[typeof(T)] = new Lazy<object>(create);
		return this;
	}

	public ToolServices Add<T>(T instance) where T : class => Add(() => instance);

	public T? Find<T>() where T : class => _services.TryGetValue(typeof(T), out var service) ? (T)service.Value : null;

	public T Require<T>() where T : class =>
		_services.TryGetValue(typeof(T), out var service)
			? (T)service.Value
			: throw new InvalidOperationException($"No {typeof(T).Name} is available to this run.");
}
