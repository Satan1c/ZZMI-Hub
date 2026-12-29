using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace ZZMI_Hub.Core.Settings;

public static partial class ReleaseChecksum
{
	public static string? Find(string notes, string asset)
	{
		foreach (var line in notes.Split('\n'))
		{
			var cells = line.Trim().Trim('|').Split('|');
			if (cells.Length == 2 && Cell(cells[0]) == asset && Sha256().IsMatch(Cell(cells[1])))
				return Cell(cells[1]).ToLowerInvariant();
		}

		return null;
	}

	public static string? FindInSums(string listing, string asset)
	{
		foreach (var line in listing.Split('\n').Select(line => line.TrimEnd('\r')))
		{
			if (line.Length > 66 && line[64] == ' ' && line[65] is ' ' or '*'
				&& line[66..] == asset && Sha256().IsMatch(line[..64]))
				return line[..64].ToLowerInvariant();
		}

		return null;
	}

	public static string Of(byte[] bytes) => Hex(SHA256.HashData(bytes));

	public static bool FileMatches(string path, string checksum)
	{
		if (!File.Exists(path))
			return false;

		using var stream = File.OpenRead(path);
		return Hex(SHA256.HashData(stream)) == checksum;
	}

	internal static string Hex(byte[] hash) => Convert.ToHexStringLower(hash);

	private static string Cell(string text) => text.Trim().Trim('`').Trim();

	[GeneratedRegex(@"\A[0-9a-fA-F]{64}\z")]
	private static partial Regex Sha256();
}
