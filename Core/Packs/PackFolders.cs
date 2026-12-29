using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Packs;

public static class PackFolders
{
	public static string Fresh(string name) => $".{name}.update-{Guid.NewGuid():N}";

	public static string Aside(string name) => $".{name}.replaced";

	public static bool IsLeftover(string name) => name.StartsWith('.');

	public static IReadOnlyList<string> List(string folder, List<Message> problems)
	{
		if (!Directory.Exists(folder))
			return [];

		try
		{
			return [.. Directory.GetDirectories(folder).Order(StringComparer.Ordinal)];
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			problems.Add(Message.Of(MessageCode.CouldNotRead, folder).Because(Message.From(exception)));
			return [];
		}
	}
}
