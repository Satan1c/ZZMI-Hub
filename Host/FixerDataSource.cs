using System.Globalization;
using System.Text.Json;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Host;

public static class FixerDataSource
{
	private static readonly Lock Gate = new();
	private static Loaded? _last;

	private sealed record Loaded(string Path, DateTime Written, FixerIndex Index, Message Description);

	public static (FixerIndex Index, Message Description) Load(string? explicitPath)
	{
		var path = FixerDataStore.Locate(explicitPath)
			?? throw new MessageException(MessageCode.NoFixerData, FixerDataStore.Wanted(explicitPath));
		var written = File.GetLastWriteTimeUtc(path);

		lock (Gate)
		{
			if (_last is not { } last || last.Path != path || last.Written != written)
				_last = Read(path, written);

			return (_last.Index, _last.Description);
		}
	}

	private static Loaded Read(string path, DateTime written)
	{
		try
		{
			var database = FixerDataStore.Load(path);
			var description = Message.Of(MessageCode.FixerDataUsed,
				path, database.Characters.Count, database.Source, database.Generated.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
			return new Loaded(path, written, new FixerIndex(database), description);
		}
		catch (Exception exception) when (exception is MessageException or IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
		{
			throw new MessageException(Message.Of(MessageCode.CouldNotRead, path).Because(Message.From(exception)));
		}
	}
}
