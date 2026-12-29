using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Data.FixerData.Storage;

public readonly record struct FixerDataUsage(long FileBytes, long PayloadBytes, long Elements)
{
	public static readonly FixerDataUsage Limits = new(
		FixerDataLimits.MaxFileBytes, FixerDataLimits.MaxPayloadBytes, FixerDataLimits.MaxElements);

	public IReadOnlyList<Message> NearLimits(FixerDataUsage? limits = null)
	{
		var caps = limits ?? Limits;

		return
		[
			.. Near(nameof(FixerDataLimits.MaxFileBytes), FileBytes, caps.FileBytes),
			.. Near(nameof(FixerDataLimits.MaxPayloadBytes), PayloadBytes, caps.PayloadBytes),
			.. Near(nameof(FixerDataLimits.MaxElements), Elements, caps.Elements),
		];
	}

	private static IEnumerable<Message> Near(string name, long used, long cap)
	{
		if (used * 100 >= cap * (100 - FixerDataLimits.WarnPercent))
			yield return Message.Of(MessageCode.FixerDataNearLimit, name, used, cap, used * 100 / cap);
	}
}
