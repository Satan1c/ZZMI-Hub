using System.Buffers;

namespace ZZMI_Hub.Core.Mods.Files;

internal static class ListedName
{
	private static readonly SearchValues<char> Coded = SearchValues.Create("%\\:\r\n");

	public static string Of(string name) => string.Concat(name.Select(character => Coded.Contains(character) ? Uri.HexEscape(character) : character.ToString()));

	public static string? Read(string entry)
	{
		if (!BackupStore.IsPlainFileName(entry))
			return null;

		var name = Uri.UnescapeDataString(entry);

		return name is not ("." or "..") && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !HubNames.IsReserved(name) ? name : null;
	}
}
