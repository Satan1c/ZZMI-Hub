using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;

namespace ZZMI_Hub.Core.Mods.Analysis;

public sealed class OverrideInfo
{
	private string? _hash;
	private bool _hashRead;
	private ILookup<string, ResourceBinding>? _bySlot;

	public required IniSection Section { get; init; }

	public string? Hash
	{
		get
		{
			if (!_hashRead)
			{
				_hash = Section.Setting("hash");
				_hashRead = true;
			}

			return _hash;
		}
	}

	public int? MatchFirstIndex => Section.IntSetting("match_first_index");

	public int? MatchIndexCount => Section.IntSetting("match_index_count");

	public IReadOnlyList<PartRef> PartRefs => PartBranches.Of(Section).Refs;

	public required IReadOnlyList<ScopedEntry> Entries { get; init; }

	public required IReadOnlyList<ResourceBinding> Bindings { get; init; }

	public required IReadOnlyList<DrawCall> Draws { get; init; }

	public required IReadOnlyList<LayoutDeclaration> Layouts { get; init; }

	public IEnumerable<ResourceBinding> InSlot(string slot) =>
		(_bySlot ??= Bindings.ToLookup(b => b.Slot, StringComparer.OrdinalIgnoreCase))[slot];

	public override string ToString() => $"[{Section.Name}] hash={Hash}";
}
