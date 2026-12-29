using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Codecs;

internal static class DayCodec
{
	private static readonly int EpochDayNumber = new DateOnly(1970, 1, 1).DayNumber;

	public static long ToDay(DateOnly date) => date.DayNumber - EpochDayNumber;

	public static DateOnly FromDay(long day) => DateOnly.FromDayNumber(ByteCursor.Narrow(day + EpochDayNumber));
}
