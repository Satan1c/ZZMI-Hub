using System.Collections.Concurrent;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.Shared.Identification.Textures;

public sealed class SharedTextures(FixerIndex index)
{
	private readonly ConcurrentDictionary<string, int> _counts = new(StringComparer.OrdinalIgnoreCase);

	public int Characters(string hash) => _counts.GetOrAdd(hash, Count);

	private int Count(string hash) =>
		index.Find(hash)
			.Where(r => r.Kind == HashKind.Texture)
			.Select(r => r.Character.Name)
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.Count();

	public bool IsShared(string hash) => Characters(hash) >= 2;
}
