using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Tools.DhashFilter;

internal readonly record struct Answer<T>(T? Value, MessageCode? Reason) where T : class
{
	public static Answer<T> Of(T value) => new(value, null);

	public static Answer<T> Skip(MessageCode reason) => new(null, reason);
}
