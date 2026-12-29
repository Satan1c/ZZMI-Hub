using System.Globalization;
using System.Numerics;

namespace ZZMI_Hub.Tests.Game.Evaluation;

internal sealed class TextureFilters(ModSections mod)
{
	private const string Register = "ps-t";
	private const string FilteredRegister = Register + "[";
	private const string Snapshot = "SnapshotInitialTextures";
	private const string Restore = "RestoreInitialTextures";
	private const int DhashBits = 64;

	private HashSet<string>? _replacedBefore;

	public static bool IsRegister(string key) => key.StartsWith(FilteredRegister, StringComparison.OrdinalIgnoreCase);

	public void Begin() => _replacedBefore = null;

	public bool Run(string list, IReadOnlyDictionary<string, string> bound)
	{
		if (list.Equals(Snapshot, StringComparison.OrdinalIgnoreCase))
			_replacedBefore = [.. bound.Keys];

		return _replacedBefore is not null && (list.Equals(Snapshot, StringComparison.OrdinalIgnoreCase) || list.Equals(Restore, StringComparison.OrdinalIgnoreCase));
	}

	public IEnumerable<string> Registers(string key, string space, GamePart? part, IReadOnlyDictionary<string, string> bound)
	{
		if (part is null || mod.Find(key[FilteredRegister.Length..^1], space) is not { } filter)
			return [];

		return part.Textures.Where(t => Finds(filter, t.Value))
			.Select(t => $"{Register}{t.Key}")
			.Where(register => !(_replacedBefore?.Contains(register) ?? bound.ContainsKey(register)));
	}

	private static bool Finds(ModSection filter, GameTexture texture)
	{
		if (texture.Traits?.Dhash is not { } dhash || (filter.Setting("match_format") is { } format && !format.Equals(texture.Traits.Format, StringComparison.OrdinalIgnoreCase)))
			return false;

		var wanted = ulong.Parse(filter.Setting("match_dhash")!, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
		var alike = 1 - (double)BitOperations.PopCount(wanted ^ dhash) / DhashBits;

		return alike >= double.Parse(filter.Setting("match_confidence")!, CultureInfo.InvariantCulture);
	}
}
