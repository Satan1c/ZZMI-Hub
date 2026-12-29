using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary;

internal static class Unstorable
{
	public static MessageException Because(string what, object? value) => new(MessageCode.FixerDataNotStorable, what, value);
}
